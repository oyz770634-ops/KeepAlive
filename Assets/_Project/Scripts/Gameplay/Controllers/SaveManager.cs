using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using UnityEngine;
using Network.Protocol; // 复用你写的 ProtobufNetSerializer
using Logger = KeepAlive.Core.Logger;
using KeepAlive.Gameplay.Data;

namespace KeepAlive.Gameplay.Controllers
{
    public static class SaveManager
    {
        // 密钥与 IV (实际项目中应拆分并随机生成，这里为演示固定)
        private static readonly byte[] AesKey = Encoding.UTF8.GetBytes("KeepAlive_AES_Key_32Bytes_Length"); // 必须是 16/24/32 字节
        private static readonly byte[] HmacKey = Encoding.UTF8.GetBytes("KeepAlive_HMAC_Key_For_Integrity!");

        private static readonly IMessageSerializer _serializer = new ProtobufNetSerializer();

        // 防抖取消源
        private static CancellationTokenSource _debounceCts;

        private static string GetSavePath(int slot) => Path.Combine(Application.persistentDataPath, $"Save_{slot}.sav");
        private static string GetMetaPath(int slot) => Path.Combine(Application.persistentDataPath, $"Save_{slot}.meta");
        private static string GetTempPath(int slot) => Path.Combine(Application.persistentDataPath, $"Save_{slot}.tmp");
        private static string GetBackupPath(int slot) => Path.Combine(Application.persistentDataPath, $"Save_{slot}.bak");


        // ================== 1. 核心泛型读写接口 (AES + HMAC + 原子写入) ==================

        /// <summary>
        /// 异步保存完整存档（泛型解耦）
        /// </summary>
        public static async Task SaveAsync<T>(int slotIndex, T data) where T : class
        {
            try
            {
                // 1. Protobuf 序列化
                byte[] rawData = _serializer.Serialize(data);
                if (rawData == null || rawData.Length == 0) return;

                // 2. AES 加密 + HMAC 签名
                byte[] finalPayload = EncryptAndSign(rawData);

                // 3. 原子写入 (先写临时文件，再替换；旧档保留为 .bak)
                string tempPath = GetTempPath(slotIndex);
                string savePath = GetSavePath(slotIndex);
                string backupPath = GetBackupPath(slotIndex);

                await File.WriteAllBytesAsync(tempPath, finalPayload);

                if (File.Exists(savePath))
                    File.Replace(tempPath, savePath, backupPath);   // 旧 .sav → .bak
                else
                    File.Move(tempPath, savePath);

                Logger.Info("SaveManager", $"槽位 {slotIndex} 存档成功 (数据大小: {finalPayload.Length} bytes)");
            }
            catch (Exception e)
            {
                Logger.Error("SaveManager", $"保存槽位 {slotIndex} 失败: {e.Message}");
            }
        }

        /// <summary>
        /// 异步读取完整存档（防御性加载：验证失败或异常直接返回 null）
        /// </summary>
        public static async Task<T> LoadAsync<T>(int slotIndex) where T : class
        {
            // ① 主档
            var result = await TryLoadFromPath<T>(GetSavePath(slotIndex));
            if (result != null) return result;

            // ② 回滚：尝试备份
            string backupPath = GetBackupPath(slotIndex);
            if (File.Exists(backupPath))
            {
                Logger.Warning("SaveManager", $"槽位 {slotIndex} 主档损坏/缺失，尝试回滚 .bak");
                var backup = await TryLoadFromPath<T>(backupPath);
                if (backup != null)
                {
                    Logger.Info("SaveManager", $"槽位 {slotIndex} 已从备份恢复");
                    return backup;
                }
            }

            return null;
        }

        /// <summary>按路径读取并解密/反序列化（防御性，失败返回 null）。</summary>
        private static async Task<T> TryLoadFromPath<T>(string path) where T : class
        {
            if (!File.Exists(path)) return null;

            try
            {
                byte[] fileData = await File.ReadAllBytesAsync(path);
                byte[] rawData = VerifyAndDecrypt(fileData);
                if (rawData == null) return null;
                return _serializer.Deserialize<T>(rawData);
            }
            catch (Exception e)
            {
                Logger.Error("SaveManager", $"读取 {path} 异常: {e.Message}");
                return null;
            }
        }

        // ================== 2. 自动保存与防抖 ==================

        /// <summary>
        /// 请求自动保存（防抖：延迟 delaySeconds 后执行，期间再次调用会重置计时）
        /// </summary>
        public static void RequestAutoSave<T>(int slotIndex, T data, float delaySeconds = 2f) where T : class
        {
            _debounceCts?.Cancel();
            _debounceCts = new CancellationTokenSource();
            var token = _debounceCts.Token;

            _ = DebounceSaveTask(slotIndex, data, delaySeconds, token);
        }

        private static async Task DebounceSaveTask<T>(int slotIndex, T data, float delay, CancellationToken token) where T : class
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delay), token);
                await SaveAsync(slotIndex, data);
            }
            catch (TaskCanceledException) { /* 被新请求打断，正常 */ }
            catch (Exception e) { Logger.Error("SaveManager", $"自动保存异常: {e.Message}"); }
        }



        // ================== 3. 元数据单独存取 (供 UI 列表使用) ==================

        public static void SaveMetaData(int slotIndex, SaveSlotMetaData meta)
        {
            meta.LastSaveTime = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            string json = JsonUtility.ToJson(meta);
            File.WriteAllText(GetMetaPath(slotIndex), json);
        }

        public static SaveSlotMetaData LoadMetaData(int slotIndex)
        {
            string path = GetMetaPath(slotIndex);
            if (!File.Exists(path)) return new Data.SaveSlotMetaData { SlotIndex = slotIndex, HasData = false };

            try
            {
                string json = File.ReadAllText(path);
                return JsonUtility.FromJson<Data.SaveSlotMetaData>(json);
            }
            catch { return new Data.SaveSlotMetaData { SlotIndex = slotIndex, HasData = false }; }
        }

        public static void DeleteSave(int slotIndex)
        {
            string[] paths =
            {
                GetSavePath(slotIndex),
                GetMetaPath(slotIndex),
                GetBackupPath(slotIndex),
                GetTempPath(slotIndex),
            };

            foreach (var p in paths)
                if (File.Exists(p)) File.Delete(p);
        }



        // ================== 4. 加密与校验底层 (AES + HMAC) ==================

        /// <summary>
        /// 加密并生成签名。数据结构：[IV 16字节] + [加密数据] + [HMAC 32字节]
        /// </summary>
        private static byte[] EncryptAndSign(byte[] rawData)
        {
            using var aes = Aes.Create();//Aes.Create() 创建一个 AES 算法实例
            aes.Key = AesKey;//Aes.Create() 在创建对象时会自动生成一个随机的强密钥。如果你不显式设置就用来加密，下次解密时密钥已经变了，必然失败。
            aes.GenerateIV();//IV（初始化向量）：用于在 CBC 等模式下增加随机性，确保相同的明文每次加密结果不同。它同样会由 Create() 自动随机生成，且必须与密文一起保存，解密时需要它来还原数据。
            byte[] iv = aes.IV;

            // 1. AES 加密
            byte[] encryptedData;
            using (var encryptor = aes.CreateEncryptor())//CreateEncryptor() / CreateDecryptor()：这是最核心的方法。它们会根据你设置的 Key、IV、Mode 等参数，返回一个 ICryptoTransform 对象。这个对象才是真正执行加密或解密变换的“执行器”。
            {
                encryptedData = encryptor.TransformFinalBlock(rawData, 0, rawData.Length);
            }

            // 2. 计算 HMAC (对 IV + 密文 进行签名)
            byte[] dataToSign = new byte[iv.Length + encryptedData.Length];
            Buffer.BlockCopy(iv, 0, dataToSign, 0, iv.Length);
            Buffer.BlockCopy(encryptedData, 0, dataToSign, iv.Length, encryptedData.Length);

            byte[] hmac;
            using (var hmacSha = new HMACSHA256(HmacKey))
            {
                hmac = hmacSha.ComputeHash(dataToSign);
            }

            // 3. 拼装最终文件格式
            byte[] finalFile = new byte[iv.Length + encryptedData.Length + hmac.Length];
            Buffer.BlockCopy(iv, 0, finalFile, 0, iv.Length);
            Buffer.BlockCopy(encryptedData, 0, finalFile, iv.Length, encryptedData.Length);
            Buffer.BlockCopy(hmac, 0, finalFile, iv.Length + encryptedData.Length, hmac.Length);

            return finalFile;// [IV 16字节][AES密文 N字节][HMAC 32字节]
            //IV || ciphertext || HMAC-SHA256(HmacKey, IV || ciphertext)
            //这是一个标准的 Encrypt-then - MAC 结构。
        }

        /// <summary>
        /// 校验并解密。返回 null 代表校验失败。
        /// </summary>
        private static byte[] VerifyAndDecrypt(byte[] fileData)
        {
            if (fileData.Length < 16 + 32) return null; // 长度不够

            // 1. 截取数据
            byte[] iv = new byte[16];
            byte[] encryptedData = new byte[fileData.Length - 16 - 32];
            byte[] hmac = new byte[32];

            Buffer.BlockCopy(fileData, 0, iv, 0, 16);
            Buffer.BlockCopy(fileData, 16, encryptedData, 0, encryptedData.Length);
            Buffer.BlockCopy(fileData, fileData.Length - 32, hmac, 0, 32);

            // 2. 校验 HMAC (防篡改)
            byte[] dataToVerify = new byte[16 + encryptedData.Length];
            Buffer.BlockCopy(iv, 0, dataToVerify, 0, 16);
            Buffer.BlockCopy(encryptedData, 0, dataToVerify, 16, encryptedData.Length);

            using var hmacSha = new HMACSHA256(HmacKey);
            byte[] computedHmac = hmacSha.ComputeHash(dataToVerify);

            // 恒定时间对比，防止时序攻击 (普通比较 == 也可以，但 FixedTimeEquals 更安全)
            if (!CryptographicOperations.FixedTimeEquals(hmac, computedHmac)) return null;

            // 3. AES 解密
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(encryptedData, 0, encryptedData.Length);
        }
    }
}
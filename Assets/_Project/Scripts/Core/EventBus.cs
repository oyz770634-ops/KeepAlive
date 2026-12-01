using System;
using System.Collections.Generic;

namespace KeepAlive.Core
{
    /// <summary>
    /// 继承了这个接口的对象可以被注册和发布再EventBus中
    /// </summary>
    public interface IEvent { }

    public static class EventBus
    {       
        // 缓存每种事件的最后一次发布，供后订阅者回放（解决订阅晚于发布的时序问题）
        private static readonly Dictionary<Type, object> _lastEvents = new();

        // 主线程模型：订阅/发布都在主线程，无需锁和并发字典
        private static readonly Dictionary<Type, Delegate> _eventDict = new();
        /// <summary>
        /// 注册事件委托
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="callback"></param>
        public static void Subscribe<T>(Action<T> callback) where T : IEvent
        {
            if (callback == null) return;
            var key = typeof(T);
            _eventDict.TryGetValue(key, out var existing);
            _eventDict[key] = Delegate.Combine(existing, callback);
        }
        public static void Subscribe<T>(Action<T> callback, bool replayLast = false) where T : IEvent
        {
            if (callback == null) return;

            var key = typeof(T);
            _eventDict.TryGetValue(key, out var existing);
            _eventDict[key] = Delegate.Combine(existing, callback);

            // 回放最后一次事件：订阅者不需要关心自己是不是晚到的
            if (replayLast && _lastEvents.TryGetValue(key, out var last))
                callback((T)last);
        }
        /// <summary>
        /// 注销事件委托
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="callback"></param>
        public static void Unsubscribe<T>(Action<T> callback) where T : IEvent
        {
            if (callback == null) return;
            var key = typeof(T);
            if (!_eventDict.TryGetValue(key, out var existing)) return;

            var newDelegate = Delegate.Remove(existing, callback);
            if (newDelegate == null) _eventDict.Remove(key);
            else _eventDict[key] = newDelegate;
        }
        /// <summary>
        /// 发布事件
        /// 发布事件只能在主线程中调用需要上层规范
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="eventData"></param>
        public static void Publish<T>(T eventData) where T : IEvent
        {
            // 无论有没有订阅者，都缓存最后一次
            _lastEvents[typeof(T)] = eventData;           
            // 加上这句，看看是不是发了之后根本没找到监听者
            if (!_eventDict.TryGetValue(typeof(T), out var existing) || existing == null)
            {
                //KeepAlive.Core.Logger.Warning("EventBus", $"事件发出去了，但是没人在听: {typeof(T).FullName}");
                return;
            }

            // 快照：防止回调内部订阅/退订破坏遍历
            var list = existing.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    // 强类型调用，无反射、无装箱
                    ((Action<T>)list[i]).Invoke(eventData);
                }
                catch (Exception e)
                {
                   KeepAlive.Core.Logger.Error("EventBus",
                        $"[EventBus] {typeof(T).Name} 回调 " +
                        $"{list[i].Method.DeclaringType?.Name}.{list[i].Method.Name} 异常:\n{e}");
                }
            }
        }

        /// <summary>
        /// 全量清空所有注册者,具体业务层不能调用，只有作为场景切换等入口可以调用
        /// </summary>
        public static void Clear()
        {
            _eventDict.Clear();
            _lastEvents.Clear();   // 场景切换时清掉旧场景的"最后状态"
        }

        /// <summary>
        /// 原因：UIBase 追踪订阅时需要按 (Type, Delegate) 批量取消，泛型版本无法通过反射高效调用，加一个非泛型重载最直接。
        /// </summary>
        /// <param name="eventType"></param>
        /// <param name="callback"></param>
        internal static void Unsubscribe(Type eventType, Delegate callback)
        {
            if (callback == null) return;
            if (!_eventDict.TryGetValue(eventType, out var existing)) return;
            var newDelegate = Delegate.Remove(existing, callback);
            if (newDelegate == null) _eventDict.Remove(eventType);
            else _eventDict[eventType] = newDelegate;
        }


       

       
    }
}
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;

public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static readonly Queue<Action> _executionQueue = new Queue<Action>();
    private static UnityMainThreadDispatcher _instance;
    private static readonly object _lock = new object();
    private static bool _isInitialized = false;
    private static int _mainThreadId;

    public static UnityMainThreadDispatcher Instance()
    {
        if (_instance == null && Application.isPlaying)
        {
            lock (_lock)
            {
                if (_instance == null)
                {
                    // 检查是否在主线程中创建实例
                    if (Thread.CurrentThread.ManagedThreadId != 1)
                    {
                        Debug.LogError("UnityMainThreadDispatcher must be created on the main thread!");
                        return null;
                    }
                    
                    GameObject obj = new GameObject("UnityMainThreadDispatcher");
                    _instance = obj.AddComponent<UnityMainThreadDispatcher>();
                    _mainThreadId = Thread.CurrentThread.ManagedThreadId;
                    DontDestroyOnLoad(obj);
                    _isInitialized = true;
                    Debug.Log("Main thread dispatcher initialized successfully");
                }
            }
        }
        return _instance;
    }

    public static bool IsInitialized() => _isInitialized && _instance != null;

    private void Update()
    {
        if (!_isInitialized) return;
        
        // 处理队列中的任务，但限制每帧最大处理数量
        int processedCount = 0;
        const int maxActionsPerFrame = 100; // 防止卡帧
        
        while (processedCount < maxActionsPerFrame)
        {
            Action action = null;
            lock (_lock)
            {
                if (_executionQueue.Count > 0)
                {
                    action = _executionQueue.Dequeue();
                }
            }
            
            if (action == null) break;
            
            try
            {
                action.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error executing action on main thread: {ex}");
            }
            
            processedCount++;
        }
    }

    public void Enqueue(Action action)
    {
        if (action == null) return;
        
        lock (_lock)
        {
            _executionQueue.Enqueue(action);
        }
    }

    public void EnqueueOrExecute(Action action)
    {
        if (action == null) return;

        // 更可靠的主线程检测
        if (IsOnMainThread())
        {
            action.Invoke();
        }
        else
        {
            Enqueue(action);
        }
    }
    
    private bool IsOnMainThread()
    {
        return Thread.CurrentThread.ManagedThreadId == _mainThreadId;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            _isInitialized = false;
            
            lock (_lock)
            {
                _executionQueue.Clear();
            }
        }
    }
}
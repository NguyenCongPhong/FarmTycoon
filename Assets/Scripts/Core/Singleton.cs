using UnityEngine;

public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;
    private static object _lock = new object();

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lock) // thread-safe
                {
                    if (_instance == null)
                    {
                        // Tìm trong scene
                        _instance = FindAnyObjectByType<T>();

                        // Nếu chưa có thì tự tạo
                        if (_instance == null)
                        {
                            //GameObject go = new GameObject(typeof(T).Name);
                            //_current = go.AddComponent<T>();
                            //DontDestroyOnLoad(go);
                            return null;
                        }
                    }
                }
            }
            return _instance;
        }
    }
}

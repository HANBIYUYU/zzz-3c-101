using UnityEngine;

public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>{
    
    private static T _instance;

    public static T MainInstance{
        get{
            if(_instance == null){
                _instance = FindFirstObjectByType<T>();
                if(_instance == null){
                    GameObject go = new GameObject(typeof(T).Name);
                    go.AddComponent<T>();
                }
            }
            return _instance;
        }
    }

    protected virtual void Awake(){
        if(_instance == null){
            _instance = (T)this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    protected virtual void OnDestroy(){
        if ((object)_instance == this)
            _instance = null;
    }

}
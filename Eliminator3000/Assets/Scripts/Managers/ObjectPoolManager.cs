using System.Collections.Generic;
using UnityEngine;

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    //private List<GameObject> poolObjectPrefabs = new List<GameObject>();
    private Dictionary<string, Queue<GameObject>> objectPools = new Dictionary<string, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Retrieves an inactive object from the pool or instantiates a new one at the specified position and rotation.
    /// </summary>
    /// <param name="_prefab">The prefab used to identify the pool and instantiate a new object if necessary.</param>
    /// <param name="_position">The world position for the object.</param>
    /// <param name="rotation">The rotation to apply to the object.</param>
    /// <returns>A pooled or newly instantiated GameObject.</returns>
    public GameObject GetPooledObject(GameObject _prefab, Vector3 _position, Quaternion rotation)
    {
        Debug.Log(_prefab.name);
        if (objectPools.ContainsKey(_prefab.name))
        {
            if (objectPools[_prefab.name].Count > 0)                        // check if there are any objects in the pool, if so return one
            {
                GameObject pooledObject = objectPools[_prefab.name].Dequeue();
                pooledObject.transform.position = _position;
                pooledObject.transform.rotation = rotation;
                pooledObject.SetActive(true);
                return pooledObject;

            }
        }
        return Instantiate(_prefab, _position, rotation);                             // if there are no objects in the pool, instantiate a new one
    }

    /// <summary>
    /// Deactivates the object and returns it to the pool for later use. If the prefab does not have a pool, it creates one.
    /// </summary>
    /// <param name="_object">The instantiated object to return to the pool.</param>
    /// <param name="_prefab">The object prefab</param>
    public void ReturnToPool(GameObject _object)
    {
        string name = _object.name.Remove(_object.name.Length - 7); // Remove "(Clone)" from the name
        if (!objectPools.ContainsKey(name))                                       // check if the prefab has a pool, if not create one
        {
            objectPools.Add(name, new Queue<GameObject>());
        }                                                                         // return the object to the pool and deactivate it
        _object.SetActive(false);
        objectPools[name].Enqueue(_object);
        Debug.Log(objectPools.Count);
    }
}

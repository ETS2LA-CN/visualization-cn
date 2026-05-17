using System.Collections.Generic;
using UnityEngine;

public class TrafficBuilder : MonoBehaviour
{

    public BackendSocket backend;
    public GameObject vehiclePrefab;
    public GameObject trailerPrefab;
    public int trailerCountPerVehicle = 2;
    public List<GameObject> vehicles = new List<GameObject>();

    // Dictionary for O(1) vehicle lookup by UID
    private Dictionary<int, GameObject> vehiclesByUID = new Dictionary<int, GameObject>();

    // Object pools for vehicles and trailers
    private Queue<GameObject> vehiclePool = new Queue<GameObject>();
    private Queue<GameObject> trailerPool = new Queue<GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        backend = GameObject.Find("Websocket Data").GetComponent<BackendSocket>();

        // Pre-populate object pool
        for (int i = 0; i < 50; i++)
        {
            GameObject v = Instantiate(vehiclePrefab, new Vector3(0, -10000, 0), Quaternion.identity);
            v.SetActive(false);
            vehiclePool.Enqueue(v);

            GameObject t0 = Instantiate(trailerPrefab, new Vector3(0, -10000, 0), Quaternion.identity);
            t0.SetActive(false);
            trailerPool.Enqueue(t0);

            GameObject t1 = Instantiate(trailerPrefab, new Vector3(0, -10000, 0), Quaternion.identity);
            t1.SetActive(false);
            trailerPool.Enqueue(t1);
        }
    }

    void SpawnVehicle(int uid)
    {
        GameObject vehicle;
        if (vehiclePool.Count > 0)
        {
            vehicle = vehiclePool.Dequeue();
            vehicle.SetActive(true);
        }
        else
        {
            vehicle = Instantiate(vehiclePrefab, new Vector3(0, 0, 0), Quaternion.identity);
        }

        vehicle.name = "Vehicle " + uid;
        vehicle.transform.parent = transform;
        vehicle.GetComponent<Vehicle>().uid = uid;
        vehicle.GetComponent<Vehicle>().trailers = new GameObject[2];

        // Get trailers from pool
        GameObject trailer0;
        if (trailerPool.Count > 0)
        {
            trailer0 = trailerPool.Dequeue();
            trailer0.SetActive(true);
        }
        else
        {
            trailer0 = Instantiate(trailerPrefab, new Vector3(0, 0, 0), Quaternion.identity);
        }
        trailer0.name = "Trailer " + uid + " 0";
        trailer0.transform.parent = transform;
        vehicle.GetComponent<Vehicle>().trailers[0] = trailer0;

        GameObject trailer1;
        if (trailerPool.Count > 0)
        {
            trailer1 = trailerPool.Dequeue();
            trailer1.SetActive(true);
        }
        else
        {
            trailer1 = Instantiate(trailerPrefab, new Vector3(0, 0, 0), Quaternion.identity);
        }
        trailer1.name = "Trailer " + uid + " 1";
        trailer1.transform.parent = transform;
        vehicle.GetComponent<Vehicle>().trailers[1] = trailer1;

        vehicles.Add(vehicle);
        vehiclesByUID[uid] = vehicle;
    }

    public void RemoveVehicle(int uid)
    {
        if (!vehiclesByUID.TryGetValue(uid, out GameObject vehicle))
        {
            return;
        }

        GameObject trailer0 = vehicle.GetComponent<Vehicle>().trailers[0];
        GameObject trailer1 = vehicle.GetComponent<Vehicle>().trailers[1];

        vehicle.SetActive(false);
        vehicle.transform.position = new Vector3(0, -10000, 0);
        vehiclePool.Enqueue(vehicle);

        trailer0.SetActive(false);
        trailer0.transform.position = new Vector3(0, -10000, 0);
        trailerPool.Enqueue(trailer0);

        trailer1.SetActive(false);
        trailer1.transform.position = new Vector3(0, -10000, 0);
        trailerPool.Enqueue(trailer1);

        vehicles.Remove(vehicle);
        vehiclesByUID.Remove(uid);
    }

    void Update()
    {
        if (backend.world == null)
        {
            return;
        }
        if (backend.world.traffic == null)
        {
            return;
        }

        foreach (VehicleClass vehicle in backend.world.traffic)
        {
            if (!vehiclesByUID.ContainsKey(vehicle.id))
            {
                SpawnVehicle(vehicle.id);
            }
        }
    }
}

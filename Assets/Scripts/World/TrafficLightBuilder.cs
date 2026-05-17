using System.Collections.Generic;
using UnityEngine;

public class TrafficLightBuilder : MonoBehaviour
{

    public List<GameObject> traffic_lights = new List<GameObject>();
    public GameObject traffic_light_prefab;
    public BackendSocket backend;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        backend = GameObject.Find("Websocket Data").GetComponent<BackendSocket>();
    }

    void Update()
    {
        if (backend.world == null)
        {
            return;
        }
        if (backend.world.traffic_lights == null)
        {
            return;
        }

        // Build HashSet of current traffic light UIDs for O(1) lookup
        HashSet<string> currentLightUIDs = new HashSet<string>();
        Dictionary<string, TrafficLight> lightByUID = new Dictionary<string, TrafficLight>();
        for (int i = 0; i < backend.world.traffic_lights.Length; i++)
        {
            string uid = backend.world.traffic_lights[i].uid;
            currentLightUIDs.Add(uid);
            lightByUID[uid] = backend.world.traffic_lights[i];
        }

        // Build dictionary of existing traffic light objects for O(1) lookup
        Dictionary<string, GameObject> existingLights = new Dictionary<string, GameObject>();
        foreach (GameObject lightObj in traffic_lights)
        {
            // Extract UID from name "Traffic Light " + uid
            if (lightObj.name.StartsWith("Traffic Light "))
            {
                string uid = lightObj.name.Substring("Traffic Light ".Length);
                existingLights[uid] = lightObj;
            }
        }

        // Process current traffic lights
        foreach (var kvp in lightByUID)
        {
            string uid = kvp.Key;
            TrafficLight traffic_light = kvp.Value;

            if (existingLights.TryGetValue(uid, out GameObject light))
            {
                // Update existing light
                string state = traffic_light.state_text;
                switch (state)
                {
                    case "Red":
                        light.transform.GetChild(0).gameObject.SetActive(true);
                        light.transform.GetChild(1).gameObject.SetActive(false);
                        light.transform.GetChild(2).gameObject.SetActive(false);
                        break;
                    case "Yellow":
                        light.transform.GetChild(0).gameObject.SetActive(false);
                        light.transform.GetChild(1).gameObject.SetActive(true);
                        light.transform.GetChild(2).gameObject.SetActive(false);
                        break;
                    case "Green":
                        light.transform.GetChild(0).gameObject.SetActive(false);
                        light.transform.GetChild(1).gameObject.SetActive(false);
                        light.transform.GetChild(2).gameObject.SetActive(true);
                        break;
                    default:
                        light.transform.GetChild(0).gameObject.SetActive(false);
                        light.transform.GetChild(1).gameObject.SetActive(false);
                        light.transform.GetChild(2).gameObject.SetActive(false);
                        break;
                }
            }
            else
            {
                // Create new traffic light
                Vector3 position = new Vector3(
                    traffic_light.position.z + 512 * traffic_light.cy,
                    traffic_light.position.y,
                    traffic_light.position.x + 512 * traffic_light.cx
                );
                GameObject traffic_light_object = Instantiate(traffic_light_prefab, position, Quaternion.Euler(traffic_light.rotation.pitch, -traffic_light.rotation.yaw - 90, traffic_light.rotation.roll));
                traffic_light_object.name = "Traffic Light " + uid;

                traffic_light_object.AddComponent<StaticObject>();
                traffic_light_object.GetComponent<StaticObject>().position = position;

                traffic_light_object.transform.parent = transform;

                traffic_lights.Add(traffic_light_object);
            }
        }

        // Remove lights that no longer exist
        for (int i = traffic_lights.Count - 1; i >= 0; i--)
        {
            GameObject lightObj = traffic_lights[i];
            if (lightObj.name.StartsWith("Traffic Light "))
            {
                string uid = lightObj.name.Substring("Traffic Light ".Length);
                if (!currentLightUIDs.Contains(uid))
                {
                    traffic_lights.RemoveAt(i);
                    Destroy(lightObj);
                }
            }
        }
    }
}

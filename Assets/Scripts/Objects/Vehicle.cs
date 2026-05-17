using UnityEngine;
using DG.Tweening;
using System.Linq;

public class Vehicle : MonoBehaviour
{
    public GameObject[] trailers;
    public BackendSocket backend;
    public TrafficBuilder trafficBuilder;
    public int uid;
    private string type = "car";

    public GameObject car;
    public GameObject van;
    public GameObject bus;
    public GameObject truck;
    public VehicleLights lights;

    Theme theme;

    // Cached trailer components for performance
    private Trailer[] cachedTrailers;
    private VehicleLights[] cachedTrailerLights;

    // Ground clearance offset - adjust this to set how high vehicles sit above the road
    // Positive values = higher (more clearance), negative values = lower (closer to road)
    private const float GROUND_CLEARANCE = -0.05f;

    // Hitch offset multiplier - percentage of trailer length to use as hitch distance
    // e.g., 0.5 = 50% of trailer length, adjust to control gap between truck and trailer
    private const float HITCH_OFFSET_MULTIPLIER = 0.5f;

    // Trailer ground clearance offset - adjust this to set how high trailers sit above the road
    // Positive values = higher (more clearance), negative values = lower (closer to road)
    private const float TRAILER_GROUND_CLEARANCE = -0.3f;

    void Start()
    {
        backend = GameObject.Find("Websocket Data").GetComponent<BackendSocket>();
        trafficBuilder = GameObject.Find("Traffic").GetComponent<TrafficBuilder>();
        theme = ThemeHandler.Instance.currentTheme;

        // Cache trailer components
        if (trailers != null)
        {
            cachedTrailers = new Trailer[trailers.Length];
            cachedTrailerLights = new VehicleLights[trailers.Length];
            for (int i = 0; i < trailers.Length; i++)
            {
                if (trailers[i] != null)
                {
                    cachedTrailers[i] = trailers[i].GetComponent<Trailer>();
                    // Also cache the two child lights
                    Transform child0 = trailers[i].transform.GetChild(0);
                    Transform child1 = trailers[i].transform.GetChild(1);
                    cachedTrailerLights[i] = child1 != null ? child1.GetComponent<VehicleLights>() : null;
                }
            }
        }
    }

    void EnableChild(int index)
    {
        for (int i = 0; i < 5; i++)
        {
            transform.GetChild(i).gameObject.SetActive(i == index);
            if(i == index)
            {
                lights = transform.GetChild(i).GetComponent<VehicleLights>();
            }
        }
    }

    void ColorChild(int index, Color color)
    {
        GameObject child = transform.GetChild(index).gameObject;
        if (child.GetComponent<MeshRenderer>() == null)
        {
            child = child.transform.GetChild(0).gameObject;
        }
        Material material = child.GetComponent<MeshRenderer>().material;
        material.color = color;
    }

    float GetLightState(int time)
    {
        int hour = Mathf.FloorToInt(time / 60) % 24;

        if (hour >= 19)
            return 1f;

        if (hour < 7)
            return 1f;

        return 0f;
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
        if (backend.truck == null) { return; }
        if (backend.truck.state == null) { return; }

        float brightness = GetLightState(backend.truck.state.time);

        if (!backend.world.trafficLookup.TryGetValue(uid, out VehicleClass self))
        {
            trafficBuilder.RemoveVehicle(uid);
            return;
        }

        int trailer_count = self.trailer_count;

        if(trailer_count != 0 && self.size.height > 2)
        {
            type = "truck";
        }
        else if (self.size.length > 8)
        {
            type = "bus";
        }
        else if (self.size.height > 1.8)
        {
            type = "van";
        }
        else
        {
            type = "car";
        }

        // Calculate vehicle position - API already provides road surface Y, just add clearance offset
        Vector3 target_position = new Vector3(
            self.position.z - backend.truck.transform.sector_y,
            self.position.y + GROUND_CLEARANCE,
            self.position.x - backend.truck.transform.sector_x
        );
        Vector3 truck_position = new Vector3(backend.truck.transform.z - backend.truck.transform.sector_y, backend.truck.transform.y, backend.truck.transform.x - backend.truck.transform.sector_x);
        if(Vector3.Distance(transform.position, target_position) > 5f)
        {
            transform.position = target_position;
            transform.DOKill();
        }
        else
        {
            transform.DOMove(target_position, 0.25f).SetLink(gameObject);
        }
        
        transform.DORotate(new Vector3(self.rotation.pitch, -self.rotation.yaw + 90, -self.rotation.roll), 0.25f).SetLink(gameObject);
        transform.localScale = new Vector3(self.size.width, self.size.height, self.size.length);

        for(int i = 0; i < 2; i++)
        {
            if (i >= trailer_count)
            {
                trailers[i].SetActive(false);
                continue;
            }

            trailers[i].SetActive(true);

            // Use cached trailer components
            if (cachedTrailers != null && i < cachedTrailers.Length && cachedTrailers[i] != null)
            {
                cachedTrailers[i].uid = uid;
                cachedTrailers[i].backend = backend;
            }

            bool isBraking = self.acceleration < -1 || self.speed < 0.1;

            if(type == "car")
            {
                trailers[i].transform.GetChild(0).gameObject.SetActive(false); // user_trailer

                trailers[i].transform.GetChild(1).gameObject.SetActive(true);  // traffic_caravan
                if (cachedTrailerLights != null && i < cachedTrailerLights.Length && cachedTrailerLights[i] != null)
                {
                    cachedTrailerLights[i].isBraking = isBraking;
                    cachedTrailerLights[i].lightIntensity = brightness;
                }
            }
            else
            {
                trailers[i].transform.GetChild(0).gameObject.SetActive(true); // user_trailer
                Transform child0 = trailers[i].transform.GetChild(0);
                VehicleLights vl0 = child0.GetComponent<VehicleLights>();
                if (vl0 != null)
                {
                    vl0.isBraking = isBraking;
                    vl0.lightIntensity = brightness;
                }

                trailers[i].transform.GetChild(1).gameObject.SetActive(false);  // traffic_caravan
            }

            // 计算拖车位置 - 使用与玩家卡车相同的方法
            // 玩家卡车使用 trailer.transform.forward
            float hitchDistance = 0f;
            if (type == "truck")
            {
                // 使用拖车长度的百分比来计算 hitch 距离（解决不同拖车长度问题）
                hitchDistance = self.trailers[i].size.length * HITCH_OFFSET_MULTIPLIER;
            }
            else
            {
                // traffic_caravan 没有 trailer_hitch，使用 API 位置差计算距离（缩短50%）
                float xDiff = self.trailers[i].position.x - self.position.x;
                float zDiff = self.trailers[i].position.z - self.position.z;
                hitchDistance = Mathf.Sqrt(xDiff * xDiff + zDiff * zDiff) * 0.5f;
            }

            // 使用拖车自身的 forward 方向，与玩家卡车一致
            Vector3 trailer_offset = trailers[i].transform.forward * hitchDistance;

            // 拖车位置 = API 位置 + 偏移
            // Y 坐标使用交通卡车的 Y（self.position.y），拖车和卡车在同一道路上
            Vector3 target_trailer_position = new Vector3(
                self.trailers[i].position.z - backend.truck.transform.sector_y,
                self.position.y + GROUND_CLEARANCE + 0.03f,
                self.trailers[i].position.x - backend.truck.transform.sector_x
            ) + trailer_offset;

            if (Vector3.Distance(trailers[i].transform.position, target_trailer_position) > 5f)
            {
                trailers[i].transform.position = target_trailer_position;
                trailers[i].transform.DOKill();
            }
            else
            {
                trailers[i].transform.DOMove(target_trailer_position, 0.25f).SetLink(gameObject);
            }
            trailers[i].transform.DORotate(new Vector3(self.trailers[i].rotation.pitch, -self.trailers[i].rotation.yaw + 90, -self.trailers[i].rotation.roll), 0.25f).SetLink(gameObject);
            trailers[i].transform.localScale = new Vector3(self.trailers[i].size.width, self.trailers[i].size.height, self.trailers[i].size.length);
        }

        float distance = Vector3.Distance(truck_position, target_position);

        if (self.is_tmp == true)
        {
            // TMP doesn't have vans
            if(type == "van") type = "truck";
        }

        if (self.is_tmp == true && self.is_trailer == true)
        {
            // TMP sends a trailer flag instead of trailers
            // behind trucks.
            type = "trailer";
        }

        switch (type)
        {
            case "car":
                EnableChild(0);
                if(backend.world.highlights != null && backend.world.highlights.vehiclesLookup.Contains(uid) && distance < 100)
                    if (backend.world.highlights.aeb)
                        ColorChild(0, theme.aebColor);
                    else
                        ColorChild(0, theme.highlightColor);
                else
                    ColorChild(0, theme.baseColor);

                break;
            case "van":
                EnableChild(1);
                if(backend.world.highlights != null && backend.world.highlights.vehiclesLookup.Contains(uid) && distance < 100)
                    if (backend.world.highlights.aeb)
                        ColorChild(1, theme.aebColor);
                    else
                        ColorChild(1, theme.highlightColor);
                else
                    ColorChild(1, theme.baseColor);

                break;
            case "bus":
                EnableChild(2);
                if(backend.world.highlights != null && backend.world.highlights.vehiclesLookup.Contains(uid) && distance < 100)
                    if (backend.world.highlights.aeb)
                        ColorChild(2, theme.aebColor);
                    else
                        ColorChild(2, theme.highlightColor);
                else
                    ColorChild(2, theme.baseColor);

                break;
            case "truck":
                EnableChild(3);
                if(backend.world.highlights != null && backend.world.highlights.vehiclesLookup.Contains(uid) && distance < 100)
                    if (backend.world.highlights.aeb)
                        ColorChild(3, theme.aebColor);
                    else
                        ColorChild(3, theme.highlightColor);
                else
                    ColorChild(3, theme.baseColor);

                break;
            case "trailer":
                EnableChild(4);
                if(backend.world.highlights != null && backend.world.highlights.vehiclesLookup.Contains(uid) && distance < 100)
                    if (backend.world.highlights.aeb)
                        ColorChild(4, theme.aebColor);
                    else
                        ColorChild(4, theme.highlightColor);
                else
                    ColorChild(4, theme.baseColor);

                break;
        }

        lights.isBraking = self.acceleration < -1 || self.speed < 0.1;
        lights.lightIntensity = brightness;
    }
}
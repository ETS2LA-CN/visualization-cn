using System.Collections.Generic;
using Baracuda.Monitoring;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Animations;

public class PlayerTruck : MonitoredBehaviour
{
    [Monitor]
    private Vector3 position;
    [Monitor]
    private Vector3 rotation;
    public BackendSocket backend;
    public GameObject trailer_prefab;
    public GameObject[] connected_trailers;
    public float last_sector_x = 0;
    public float last_sector_y = 0;

    Theme theme;

    // Cached components for performance
    private MeshRenderer truckMeshRenderer;
    private Queue<GameObject> trailerPool = new Queue<GameObject>();
    private const int TrailerPoolSize = 5;

    void Start()
    {
        theme = ThemeHandler.Instance.currentTheme;

        // Cache frequently accessed components
        truckMeshRenderer = transform.GetChild(1).GetChild(0).gameObject.GetComponent<MeshRenderer>();

        // Pre-populate trailer pool
        for (int i = 0; i < TrailerPoolSize; i++)
        {
            GameObject trailer = Instantiate(trailer_prefab);
            trailer.SetActive(false);
            trailerPool.Enqueue(trailer);
        }
    }

    Vector3 GlobalToSector(Vector3 global, float sector_x, float sector_y)
    {
        return new Vector3(
            global.x - sector_y, 
            global.y, 
            global.z - sector_x
        );
    }

    Vector3 SectorToGlobal(Vector3 sector, float sector_x, float sector_y)
    {
        return new Vector3(
            sector.x + sector_y, 
            sector.y, 
            sector.z + sector_x
        );
    }

    void Update()
    {
        if(backend.truck == null)
        {
            return;
        }
        if(backend.truck.transform != null)
        {
            Vector3 new_position = GlobalToSector(
                new Vector3(
                    backend.truck.transform.z, 
                    backend.truck.transform.y, 
                    backend.truck.transform.x
                ),
                backend.truck.transform.sector_x, backend.truck.transform.sector_y
            );

            if(backend.truck.transform.sector_y != last_sector_y || backend.truck.transform.sector_x != last_sector_x)
            {
                Debug.Log("Sector Change");
                Vector3 old_global = SectorToGlobal(transform.position, last_sector_x, last_sector_y);
                Vector3 old_global_current_sector = GlobalToSector(old_global, backend.truck.transform.sector_x, backend.truck.transform.sector_y);
                transform.position = old_global_current_sector;
                transform.DOKill();
                transform.DOMove(new_position, 0.2f);
            }
            else
            {
                transform.DOMove(new_position, 0.2f);
            }


            transform.DORotateQuaternion(Quaternion.Euler(
                -backend.truck.transform.ry, 
                -backend.truck.transform.rx - 90, 
                backend.truck.transform.rz
            ), 0.2f);

            position = transform.position;
            rotation = transform.rotation.eulerAngles;
        }

        if(backend.truck.trailers != null)
        {
            // Ensure connected_trailers array is large enough
            if (connected_trailers == null || connected_trailers.Length < backend.truck.trailers.Length)
            {
                int newSize = backend.truck.trailers.Length;
                GameObject[] newTrailers = new GameObject[newSize];

                // Copy existing trailers
                if (connected_trailers != null)
                {
                    for (int j = 0; j < connected_trailers.Length; j++)
                    {
                        newTrailers[j] = connected_trailers[j];
                    }
                }

                // Create new trailers from pool
                for (int j = (connected_trailers != null ? connected_trailers.Length : 0); j < newSize; j++)
                {
                    if (trailerPool.Count > 0)
                    {
                        newTrailers[j] = trailerPool.Dequeue();
                        newTrailers[j].SetActive(true);
                    }
                    else
                    {
                        newTrailers[j] = Instantiate(trailer_prefab);
                    }
                    newTrailers[j].transform.GetChild(0).GetChild(0).gameObject.GetComponent<Renderer>().material = truckMeshRenderer.material;
                    newTrailers[j].transform.GetChild(0).localScale = new Vector3(1, 1.33f, 2);
                }

                // Return excess trailers to pool
                if (connected_trailers != null)
                {
                    for (int j = newSize; j < connected_trailers.Length; j++)
                    {
                        connected_trailers[j].SetActive(false);
                        connected_trailers[j].transform.position = new Vector3(0, -10000, 0);
                        trailerPool.Enqueue(connected_trailers[j]);
                    }
                }

                connected_trailers = newTrailers;
            }

            for(int i = 0; i < backend.truck.trailers.Length; i++)
            {
                GameObject trailer = connected_trailers[i];
                if (trailer == null) continue;

                GameObject trailer_hitch = trailer.transform.GetChild(0).Find("trailer_hitch").gameObject;

                Vector3 api_hook = new Vector3(
                    backend.truck.trailers[i].hook_z,
                    backend.truck.trailers[i].hook_y,
                    backend.truck.trailers[i].hook_x
                );

                float distance = api_hook.x + trailer_hitch.transform.localPosition.x;
                Vector3 trailer_offset = trailer.transform.forward * distance;

                Vector3 api_position = new Vector3(
                    backend.truck.trailers[i].z - backend.truck.transform.sector_y,
                    backend.truck.trailers[i].y + 1,
                    backend.truck.trailers[i].x - backend.truck.transform.sector_x
                );

                if (backend.truck.transform.sector_y != last_sector_y || backend.truck.transform.sector_x != last_sector_x)
                {
                    Vector3 old_global = SectorToGlobal(trailer.transform.position, last_sector_x, last_sector_y);
                    Vector3 old_global_current_sector = GlobalToSector(old_global, backend.truck.transform.sector_x, backend.truck.transform.sector_y);
                    trailer.transform.position = old_global_current_sector;
                    trailer.transform.DOKill();
                    trailer.transform.DOMove(api_position + trailer_offset, 0.2f);
                }
                else
                {
                    trailer.transform.DOMove(api_position + trailer_offset, 0.2f);
                }

                Vector3 api_rotation = new Vector3(
                    backend.truck.trailers[i].ry,
                    -backend.truck.trailers[i].rx + 90,
                    -backend.truck.trailers[i].rz
                );
                trailer.transform.DORotate(api_rotation, 0.2f);
            }
        }

        if (backend.truck.transform != null)
        {
            last_sector_x = backend.truck.transform.sector_x;
            last_sector_y = backend.truck.transform.sector_y;
        }
    
        truckMeshRenderer.material.color = theme.baseColor;
    }
}

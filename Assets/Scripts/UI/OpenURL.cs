using UnityEngine;

public class OpenURL : MonoBehaviour
{
    public string url = "https://ko-fi.com/tumppi066";

    public void Open()
    {
        Application.OpenURL(url);
    }
}

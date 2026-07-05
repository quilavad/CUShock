using UnityEngine.Networking;
using System.Text;

public class PiShockWebController
{
    public const string BaseURL = "https://api.pishock.com/Shockers";

    public static void Trigger(string apiKey, int shockerId, int op, int intensity, int duration)
    {
        UnityWebRequest uwr = new UnityWebRequest(BaseURL + "/" + shockerId);
        uwr.method = "POST";
		uwr.SetRequestHeader ("X-PiShock-Api-Key", apiKey);
		uwr.SetRequestHeader ("Content-Type", "application/json");

        string json = "{" +
            "\"AgentName\":\"CUShock\"," +
            "\"Operation\":" + op + "," +
            "\"Intensity\":" + intensity + "," +
            "\"Duration\":" + duration +
        "}";
        uwr.uploadHandler = new UploadHandlerRaw (Encoding.UTF8.GetBytes(json));

		uwr.Send();
    }
}
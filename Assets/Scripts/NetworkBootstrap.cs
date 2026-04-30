using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// Minimal connection UI. Shows Host / Client buttons before any session starts.
/// </summary>
public class NetworkBootstrap : MonoBehaviour
{
    private const float PanelWidth  = 260f;
    private const float PanelHeight = 200f;

    private string _address = "127.0.0.1";
    private string _portStr = "7777";

    private static readonly GUIStyle LabelStyle  = new();
    private static readonly GUIStyle ButtonStyle = new();

    private void OnGUI()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null) return;

        float x = (Screen.width  - PanelWidth)  * 0.5f;
        float y = (Screen.height - PanelHeight) * 0.5f;

        if (nm.IsClient || nm.IsServer)
        {
            GUI.Label(new Rect(10, 10, 300, 25),
                $"Modo: {(nm.IsHost ? "Host" : "Client")}  |  " +
                $"Jugadores: {nm.ConnectedClients.Count}");
            return;
        }

        GUILayout.BeginArea(new Rect(x, y, PanelWidth, PanelHeight), GUI.skin.box);

        GUILayout.Label("Dirección IP:");
        _address = GUILayout.TextField(_address);

        GUILayout.Label("Puerto:");
        _portStr = GUILayout.TextField(_portStr);

        GUILayout.Space(6);

        if (GUILayout.Button("Crear partida (Host)"))
            StartSession(host: true);

        if (GUILayout.Button("Unirse (Client)"))
            StartSession(host: false);

        GUILayout.EndArea();
    }

    private void StartSession(bool host)
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport != null && ushort.TryParse(_portStr, out ushort port))
        {
            transport.SetConnectionData(_address, port);
        }

        if (host)
            NetworkManager.Singleton.StartHost();
        else
            NetworkManager.Singleton.StartClient();
    }
}

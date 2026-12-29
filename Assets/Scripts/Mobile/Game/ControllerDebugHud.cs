using UnityEngine;

/// <summary>
/// HUD de debug para ver os pacotes do controlador em tempo real.
/// </summary>
public class ControllerDebugHud : MonoBehaviour
{
    [SerializeField] private AndroidControllerReceiver receiver;
    [SerializeField] private int fontSize = 15;

    private GUIStyle labelStyle;

    private void Awake()
    {
        if (receiver == null)
            receiver = GetComponent<AndroidControllerReceiver>();
        if (receiver == null)
            receiver = FindAnyObjectByType<AndroidControllerReceiver>();
    }

    private void OnGUI()
    {
        if (receiver == null)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = fontSize;
            labelStyle.richText = true;
        }

        ControllerPacket packet = receiver.Latest;
        bool connected = receiver.IsConnected;

        string stateText = connected
            ? "<color=#3ddc84><b>LIGADO</b></color>"
            : "<color=#ff5a5a><b>SEM CONEXÃO</b></color>";

        string lastPacketText = receiver.HasReceivedAnyPacket
            ? $"{receiver.SecondsSinceLastPacket:F2}s"
            : "à espera...";

        GUILayout.BeginArea(new Rect(10f, 10f, 330f, 170f), GUI.skin.box);

        GUILayout.Label($"Controlador Android (UDP : {receiver.Port})", labelStyle);
        GUILayout.Label($"Estado: {stateText}", labelStyle);

        if (packet != null)
        {
            GUILayout.Label($"v: {packet.v}  seq: {packet.seq}", labelStyle);
            GUILayout.Label(
                $"x: {packet.x:F3}  y: {packet.y:F3}  z: {packet.z:F3}",
                labelStyle
            );
            GUILayout.Label(
                $"Potência: {packet.power:P0}",
                labelStyle
            );
        }
        else
        {
            GUILayout.Label("v: -  seq: -", labelStyle);
            GUILayout.Label("x: -  y: -", labelStyle);
        }

        GUILayout.Label($"Último pacote: {lastPacketText}", labelStyle);

        GUILayout.EndArea();
    }
}
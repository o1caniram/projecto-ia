
using System;

[Serializable]
public class ControllerPacket
{
    public const int CurrentVersion = 4;

    public int v;
    public int seq;
    public string senderSession;
    public float x;
    public float y;
    public float z;
    public float power;
    public bool serve;
    public int serveRequestId;
}

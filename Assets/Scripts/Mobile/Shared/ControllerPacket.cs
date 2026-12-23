using System;

[Serializable]
public class ControllerPacket
{
    // Versao do protocolo
    public int v;

    // Número de sequencia do pacote
    public int seq;

    // Posição em x e y do joystick
    public float x;
    public float y;    
}

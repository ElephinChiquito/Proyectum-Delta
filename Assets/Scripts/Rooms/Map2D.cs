using UnityEngine;

/// <summary>
/// Coordenadas de la habitación actual en el mapa 2D de salas.
/// Norte/sur mueven Y; este/oeste mueven X. Las usan DoorBehaviour (al viajar),
/// GeneradorDeEscena3D (para el nombre "escena X_Y.json") y DoorExists.
/// </summary>
public class Map2D : MonoBehaviour
{
    // NOTA: [SerializeField] no tiene efecto en campos static (Unity no serializa estáticos).
    // Se puede quitar el atributo. Al ser static, el valor se pierde al cerrar el juego:
    // siempre se empieza en la sala (0, 0).
    /// <summary>Coordenada X de la sala actual (este +, oeste -).</summary>
    [SerializeField] public static int x;
    /// <summary>Coordenada Y de la sala actual (norte +, sur -).</summary>
    [SerializeField] public static int y;

    /// <summary>Al arrancar, se empieza en la sala (0, 0).</summary>
    public void Start()
    {
        x = 0;
        y = 0;
    }
}
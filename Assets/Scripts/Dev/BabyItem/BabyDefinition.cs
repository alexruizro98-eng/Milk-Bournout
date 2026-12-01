using UnityEngine;


//Datos de un tipo de bebé.

[CreateAssetMenu(fileName = "BabyDefinition", menuName = "Stroller/Baby")]
public class BabyDefinition : ScriptableObject
{
    public string displayName = "Bebé";

    [Tooltip("Puntos que da este bebé si llega a la meta a bordo (se usará más adelante).")]
    public int points = 100;

    [Tooltip("Resistencia del bebé (se usará en el paso de estabilidad).")]
    public float maxStability = 100f;
}

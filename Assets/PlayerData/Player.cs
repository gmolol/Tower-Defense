using UnityEngine;

[CreateAssetMenu(fileName = "Player", menuName = "Scriptable Objects/Player")]
public class Player : ScriptableObject
{
    public int riftShard;
    public enum characters 
    {
        chOne,
        chTwo,
        chThree
    }

    public enum decks 
    {
        dOne, 
        dTwo, 
        dThree
    }
}

using UnityEngine;
public class PosisiSpawnPlayer : MonoBehaviour
{
    void Start()
    {
        if (!string.IsNullOrEmpty(PindahArea.namaPintuMasuk))
        {
            GameObject titik = GameObject.Find(PindahArea.namaPintuMasuk);
            if (titik != null) transform.position = titik.transform.position;
        }
    }
}
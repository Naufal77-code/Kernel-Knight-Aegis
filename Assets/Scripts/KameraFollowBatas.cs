using UnityEngine;

public class KameraFollowBatas : MonoBehaviour
{
    public Transform targetPlayer;
    public Transform folderBackground; // <-- Ganti dari SpriteRenderer ke Transform (masukin Map_Atas)
    public float kecepatanKamera = 5f;

    public float minX, maxX, minY, maxY;
    private Camera cam;
    private bool batasValid = false;

    void Start()
    {
        cam = GetComponent<Camera>();
        HitungBatasMap(folderBackground);
    }

    // Fungsi ini juga bisa kamu panggil nanti pas pindah ke area goa di bawah!
    public void HitungBatasMap(Transform targetFolder)
    {
        if (targetFolder == null) return;

        SpriteRenderer[] semuaSprite = targetFolder.GetComponentsInChildren<SpriteRenderer>();
        if (semuaSprite.Length == 0) return;

        // Gabungkan ukuran ke-4 bagian gambar jadi satu Bounds utuh
        Bounds batasGabungan = semuaSprite[0].bounds;
        for (int i = 1; i < semuaSprite.Length; i++)
        {
            batasGabungan.Encapsulate(semuaSprite[i].bounds);
        }

        float setengahTinggi = cam.orthographicSize;
        float setengahLebar = setengahTinggi * cam.aspect;

        minX = batasGabungan.min.x + setengahLebar;
        maxX = batasGabungan.max.x - setengahLebar;
        minY = batasGabungan.min.y + setengahTinggi;
        maxY = batasGabungan.max.y - setengahTinggi;

        // Jaga-jaga kalau ukuran map lebih kecil dari layar kamera
        if (minX > maxX) minX = maxX = batasGabungan.center.x;
        if (minY > maxY) minY = maxY = batasGabungan.center.y;

        batasValid = true;
    }

    void LateUpdate()
    {
        if (targetPlayer == null || !batasValid) return;

        float targetX = Mathf.Clamp(targetPlayer.position.x, minX, maxX);
        float targetY = Mathf.Clamp(targetPlayer.position.y, minY, maxY);

        Vector3 posisiBaru = new Vector3(targetX, targetY, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, posisiBaru, kecepatanKamera * Time.deltaTime);
    }
}
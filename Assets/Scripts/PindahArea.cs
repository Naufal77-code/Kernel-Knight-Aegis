using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PindahArea : MonoBehaviour
{
    // Baris ini dibiarkan agar script lama PosisiSpawnPlayer.cs tidak error
    public static string namaPintuMasuk;

    [Header("Target Area & Posisi")]
    public Transform titikSpawnTujuan;      // Drag Spawn_Goa ke sini
    public Transform folderMapTujuan;       // Drag Map_Goa ke sini
    public GameObject lantaiAreaLama;       // Drag Area1_Lantai ke sini
    public GameObject lantaiAreaBaru;       // Drag Goa_Lantai ke sini

    [Header("Referensi Kamera & Fade")]
    public KameraFollowBatas scriptKamera;  // Drag Main Camera ke sini
    public Image layarFade;                 // Drag LayarFade di dalam Canvas ke sini
    public float durasiFade = 0.35f;

    [Header("Efek Jatuh dari Atas")]
    public float kecepatanJatuhAwal = -5f;  // Kecepatan karakter meluncur turun saat muncul

    private bool sedangTransisi = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !sedangTransisi)
        {
            StartCoroutine(ProsesPindah(other.transform));
        }
    }

    private IEnumerator ProsesPindah(Transform player)
    {
        sedangTransisi = true;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        float gravitasiAsli = 1f;

        // 1. Layar menggelap (Fade Out)
        yield return StartCoroutine(FadeLayar(0f, 1f));

        // 2. Tukar lantai aktif
        if (lantaiAreaLama != null) lantaiAreaLama.SetActive(false);
        if (lantaiAreaBaru != null) lantaiAreaBaru.SetActive(true);

        // 3. Pindahkan karakter ke langit-langit goa & tahan sementara selama layar gelap
        player.position = titikSpawnTujuan.position;
        if (rb != null)
        {
            gravitasiAsli = rb.gravityScale;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        // 4. Update batas kamera ke Map_Goa & langsung kunci posisi kamera di dalam batas
        scriptKamera.HitungBatasMap(folderMapTujuan);
        float camX = Mathf.Clamp(titikSpawnTujuan.position.x, scriptKamera.minX, scriptKamera.maxX);
        float camY = Mathf.Clamp(titikSpawnTujuan.position.y, scriptKamera.minY, scriptKamera.maxY);
        scriptKamera.transform.position = new Vector3(camX, camY, scriptKamera.transform.position.z);

        // 5. Lepas gravitasi & beri dorongan jatuh ke bawah tepat saat layar mulai terang
        if (rb != null)
        {
            rb.gravityScale = gravitasiAsli;
            rb.linearVelocity = new Vector2(0f, kecepatanJatuhAwal);
        }

        // 6. Layar terang kembali (Fade In)
        yield return StartCoroutine(FadeLayar(1f, 0f));

        sedangTransisi = false;
    }

    private IEnumerator FadeLayar(float awal, float akhir)
    {
        if (layarFade == null) yield break;

        float waktu = 0f;
        Color warna = layarFade.color;

        while (waktu < durasiFade)
        {
            waktu += Time.deltaTime;
            warna.a = Mathf.Lerp(awal, akhir, waktu / durasiFade);
            layarFade.color = warna;
            yield return null;
        }

        warna.a = akhir;
        layarFade.color = warna;
    }
}
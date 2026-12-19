using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TransisiBackground : MonoBehaviour
{
    public Transform player;
    public SpriteRenderer bgRenderer;
    public Image layarFade;
    public Sprite[] daftarBackground;
    public GameObject[] daftarLantai;
    public float durasiFade = 0.35f;
    public float jarakDariTepi = 0.8f;

    private int indexSekarang = 0;
    private bool sedangTransisi = false;
    private Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (layarFade != null)
        {
            Color c = layarFade.color;
            c.a = 0f;
            layarFade.color = c;
        }

        for (int i = 0; i < daftarLantai.Length; i++)
        {
            if (daftarLantai[i] != null)
                daftarLantai[i].SetActive(i == 0);
        }
    }

    void Update()
    {
        if (sedangTransisi || player == null) return;

        float setengahLebar = cam.orthographicSize * cam.aspect;
        float batasKananKamera = cam.transform.position.x + setengahLebar;
        float batasKiriKamera = cam.transform.position.x - setengahLebar;

        if (player.position.x >= batasKananKamera && indexSekarang < daftarBackground.Length - 1)
        {
            StartCoroutine(GantiArea(indexSekarang + 1, true));
        }
        else if (player.position.x <= batasKiriKamera && indexSekarang > 0)
        {
            StartCoroutine(GantiArea(indexSekarang - 1, false));
        }
    }

    IEnumerator GantiArea(int indexBaru, bool masukDariKiri)
    {
        sedangTransisi = true;

        // Layar memudar ke hitam
        for (float t = 0; t < durasiFade; t += Time.deltaTime)
        {
            SetAlpha(t / durasiFade);
            yield return null;
        }
        SetAlpha(1f);

        // Ganti gambar background & lantai sesuai area baru
        indexSekarang = indexBaru;
        bgRenderer.sprite = daftarBackground[indexSekarang];

        for (int i = 0; i < daftarLantai.Length; i++)
        {
            if (daftarLantai[i] != null)
                daftarLantai[i].SetActive(i == indexSekarang);
        }

        // Hitung posisi pojok berdasarkan tepi gambar background baru
        float setengahLebar = cam.orthographicSize * cam.aspect;
        Bounds batasBg = bgRenderer.bounds;

        float posisiPlayerX;
        float posisiKameraX;

        if (masukDariKiri)
        {
            posisiPlayerX = batasBg.min.x + jarakDariTepi;
            posisiKameraX = batasBg.min.x + setengahLebar;
        }
        else
        {
            posisiPlayerX = batasBg.max.x - jarakDariTepi;
            posisiKameraX = batasBg.max.x - setengahLebar;
        }

        player.position = new Vector3(posisiPlayerX, player.position.y, player.position.z);
        cam.transform.position = new Vector3(posisiKameraX, cam.transform.position.y, cam.transform.position.z);

        // Layar kembali terang
        for (float t = 0; t < durasiFade; t += Time.deltaTime)
        {
            SetAlpha(1f - (t / durasiFade));
            yield return null;
        }
        SetAlpha(0f);

        sedangTransisi = false;
    }

    void SetAlpha(float a)
    {
        if (layarFade == null) return;
        Color c = layarFade.color;
        c.a = Mathf.Clamp01(a);
        layarFade.color = c;
    }
}
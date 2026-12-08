using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public sealed class IntroDialogueLine
{
    public string characterName;
    [TextArea(3, 6)] public string text;
}

public class IntroDialogueController : MonoBehaviour
{
    public static bool IsGameplayGuideActive { get; private set; }

    [Header("Dialog (ubah langsung di script)")]
    private List<IntroDialogueLine> lines = new List<IntroDialogueLine>
    {
        new IntroDialogueLine
{
    characterName = "Cleofolia",
    text = "Uhuk... ini di mana ya? Kepalaku pusing banget. Tapi kok kayak desa yang dulu pernah kutinggali..."
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Oh, sudah bangun rupanya. Pelan-pelan saja, Nak. Selamat datang kembali di Desa Wanasari."
},
new IntroDialogueLine
{
    characterName = "Cleofolia ",
    text = "Wanasari? Jadi benar ini desa itu... Maaf, Bapak siapa ya? Dan kenapa aku bisa di sini?"
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Aku Tetua di desa ini. Tadi kamu pingsan di depan kebun tua di ujung desa. Tenang saja, nanti kujelaskan pelan-pelan."
},
new IntroDialogueLine
{
    characterName = "Cleofolia  ",
    text = "Namaku Cleofolia. Aku pulang ke Wanasari karena belum punya pekerjaan tetap dan tabunganku hampir habis. Tapi sebenarnya apa yang terjadi di desa ini?"
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Beberapa hari ini udara Wanasari memburuk. Asap dari pabrik di sekitar desa bercampur dengan kabut asap kiriman dari kebakaran hutan. Beberapa warga mulai batuk."
},
new IntroDialogueLine
{
    characterName = "Cleofolia",
    text = "Pantesan langitnya kelihatan kuning... Eh, tunggu. Kebun tua itu, apa itu kebun TOGA milik Nenek?"
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Betul. Dulu tanaman obat dari kebun itu jadi bekal kesehatan warga. Sejak Nenekmu tiada, belum ada yang merawatnya. Tanamannya layu satu per satu."
},
new IntroDialogueLine
{
    characterName = "Cleofolia",
    text = "Dulu kebunnya hijau banget. Nenek sering meracik daun-daunnya waktu aku lagi nggak enak badan..."
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Makanya, kalau kamu mau, kebun itu bisa kamu hidupkan lagi. Cangkul Nenekmu masih tersimpan rapi. Mulai aja dari menggemburkan tanah, lalu tanam bibit pertamamu."
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Tanaman perlu disiram dan dirawat tiap hari, kalau diabaikan bisa layu. Kompos dan pupuk bakal sangat membantu."
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Hasil panennya bisa kamu jual untuk mendapatkan koin. Koin itu bisa dipakai membeli bibit dan pupuk lagi. Kalau kebun ini dikelola dengan tekun, hasilnya bisa membantu memperbaiki keadaanmu dan menjadi sumber penghidupan."
},
new IntroDialogueLine
{
    characterName = "Cleofolia  ",
    text = "Berarti aku bisa mulai membangun penghidupan dari kebun ini, ya? Aku akan berusaha merawatnya dan menggunakan hasil panen sebaik mungkin."
},
new IntroDialogueLine
{
    characterName = "Cleofolia ",
    text = "Oke, aku mau coba. Aku nggak mau kebun Nenek terbengkalai begitu aja."
},
new IntroDialogueLine
{
    characterName = "Tetua Desa",
    text = "Nah, begitu dong. Pelan-pelan saja, yang penting dinikmati. Selamat berkebun, Nak!"
},
new IntroDialogueLine
{
    characterName = "Cleofolia",
    text = "Siap, Tetua. Yuk, kita hijaukan Wanasari lagi!"
},
 new IntroDialogueLine
        {
            characterName = "Panduan",
            text = "Gerakkan pemain dengan tombol WASD atau panah. Tahan Right Shift untuk berlari. Pilih bibit atau alat dari toolbar; tombol angka 1-9 juga bisa memilih slot."
        },
        new IntroDialogueLine
        {
            characterName = "Panduan",
            text = "Pilih cangkul di toolbar, arahkan kotak target ke petak, lalu klik petaknya. Setelah tanah siap, pilih bibit dan klik petak untuk menanam."
        },
        new IntroDialogueLine
        {
            characterName = "Panduan",
            text = "Pilih penyiram dan klik petak untuk menyiram. Tombol F memakai alat atau bibit pada petak target. Tanaman tumbuh jika dirawat; panen tanaman matang dengan mengklik petaknya."
        },
        new IntroDialogueLine
        {
            characterName = "Panduan",
            text = "Tekan I untuk mengambil hasil yang jatuh di dekatmu. Jual panen untuk mendapat koin, belilah bibit, dan manfaatkan kompos atau pupuk. Tekan Escape untuk membuka menu jeda."
        }
    };

    [Header("Scene")]
    [SerializeField] private string gameplaySceneName = "My Farm";

    [Header("UI (otomatis dicari berdasarkan nama GameObject)")]
    [SerializeField] private TMP_Text characterNameText;
    [SerializeField] private TMP_Text gameSystemNameText;
    [Header("Nama karakter berbentuk gambar (dua GameObject Image)")]
    [SerializeField] private Image cleofoliaNameImage;
    [SerializeField] private Image villageElderNameImage;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Image portraitImage;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private Image startButtonImage;
    [SerializeField] private Image introBackground;
    [SerializeField] private Sprite introBackgroundSprite;
    [SerializeField] private GameObject gameplayGuideDarkBackground;

    [Header("Portrait per karakter (atur di Inspector)")]
    [SerializeField] private Sprite MainPortrait;
    [SerializeField] private Sprite villageElderPortrait;
    [SerializeField] private Sprite MainPortrait2;
    [SerializeField] private Sprite MainPortrait3;

    [Header("Portrait panduan (opsional)")]
    [SerializeField] private Sprite guidePortrait;

    private int currentLine;
    private Sprite fallbackPortrait;
    private bool fallbackPortraitWasEnabled;
    private Image nextButtonImage;
    private Sprite nextButtonSprite;
    private Canvas dialogueCanvas;
    private bool waitingForGameplay;
    private bool showingGameplayGuide;

    private void Awake()
    {
        AutoAssignUI();
        if (gameplayGuideDarkBackground != null)
            gameplayGuideDarkBackground.SetActive(false);

        if (introBackground != null && introBackgroundSprite != null)
            introBackground.sprite = introBackgroundSprite;

        if (nextButton != null)
        {
            nextButtonImage = nextButton.GetComponent<Image>();
            if (nextButtonImage != null)
                nextButtonSprite = nextButtonImage.sprite;
        }

        if (dialogueCanvas == null && portraitImage != null)
            dialogueCanvas = portraitImage.GetComponentInParent<Canvas>();

        if (portraitImage != null)
        {
            fallbackPortrait = portraitImage.sprite;
            fallbackPortraitWasEnabled = portraitImage.enabled;
        }

        if (nextButton != null)
            nextButton.onClick.AddListener(ShowNextLine);
        if (skipButton != null)
            skipButton.onClick.AddListener(ContinueToGame);
    }

    private void Start()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;

        if (lines == null || lines.Count == 0)
        {
            Debug.LogError("[IntroDialog] Daftar dialog kosong. Tambahkan setidaknya satu baris di script.", this);
            return;
        }

        if (dialogueText == null)
        {
            Debug.LogError("[IntroDialog] Text dialog tidak ditemukan. Pastikan ada TMP bernama DialogueText.", this);
            return;
        }

        DisplayCurrentLine();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (showingGameplayGuide && IsGameplayGuideActive)
        {
            IsGameplayGuideActive = false;
            Time.timeScale = 1f;
        }

        if (nextButton != null)
            nextButton.onClick.RemoveListener(ShowNextLine);
        if (skipButton != null)
            skipButton.onClick.RemoveListener(ContinueToGame);
    }

    public void ShowNextLine()
    {
        if (lines == null || lines.Count == 0)
            return;

        int nextLine = currentLine + 1;
        if (showingGameplayGuide)
        {
            if (nextLine >= lines.Count)
                FinishGameplayGuide();
            else
            {
                currentLine = nextLine;
                DisplayCurrentLine();
            }
            return;
        }

        if (nextLine >= lines.Count)
        {
            ContinueToGame();
            return;
        }

        currentLine = nextLine;
        if (IsGuideLine(currentLine))
        {
            BeginGameplayGuide();
            return;
        }

        DisplayCurrentLine();
    }

    public void ContinueToGame()
    {
        if (showingGameplayGuide)
        {
            FinishGameplayGuide();
            return;
        }

        int firstGuideLine = FindFirstGuideLine();
        if (firstGuideLine >= 0)
        {
            currentLine = firstGuideLine;
            BeginGameplayGuide();
            return;
        }

        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[IntroDialog] Nama scene gameplay belum diisi.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void BeginGameplayGuide()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[IntroDialog] Nama scene gameplay belum diisi.", this);
            return;
        }

        if (dialogueCanvas == null)
        {
            Debug.LogError("[IntroDialog] Canvas dialog tidak ditemukan; panduan tidak dapat dibawa ke My Farm.", this);
            return;
        }

        if (introBackground != null)
            introBackground.gameObject.SetActive(false);
        else
            DisableIntroBackground();

        dialogueCanvas.sortingOrder = 100;
        dialogueCanvas.transform.localScale = Vector3.one;
        DontDestroyOnLoad(dialogueCanvas.gameObject);
        DontDestroyOnLoad(transform.root.gameObject);

        waitingForGameplay = true;
        showingGameplayGuide = true;
        IsGameplayGuideActive = true;
        Time.timeScale = 0f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!waitingForGameplay || scene.name != gameplaySceneName)
            return;

        waitingForGameplay = false;
        StartCoroutine(ShowGuideAfterGameplayStarts());
    }

    private System.Collections.IEnumerator ShowGuideAfterGameplayStarts()
    {
        yield return null;
        Time.timeScale = 0f;
        if (gameplayGuideDarkBackground != null)
            gameplayGuideDarkBackground.SetActive(true);
        DisplayCurrentLine();
    }

    private void FinishGameplayGuide()
    {
        IsGameplayGuideActive = false;
        showingGameplayGuide = false;
        Time.timeScale = 1f;
        if (gameplayGuideDarkBackground != null)
            gameplayGuideDarkBackground.SetActive(false);
        GameObject canvasObject = dialogueCanvas != null ? dialogueCanvas.gameObject : null;
        GameObject managerRoot = transform.root.gameObject;
        if (canvasObject != null)
            Destroy(canvasObject);
        Destroy(managerRoot);
    }

    private bool IsGuideLine(int index)
    {
        return index >= 0 && index < lines.Count
            && lines[index] != null
            && string.Equals(lines[index].characterName, "Panduan", StringComparison.OrdinalIgnoreCase);
    }

    private int FindFirstGuideLine()
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (IsGuideLine(i))
                return i;
        }

        return -1;
    }

    private void DisableIntroBackground()
    {
        if (dialogueCanvas == null)
            return;

        foreach (Transform child in dialogueCanvas.transform)
        {
            if (NormalizeName(child.name).StartsWith("background"))
                child.gameObject.SetActive(false);
        }
    }

    private void DisplayCurrentLine()
    {
        IntroDialogueLine line = lines[currentLine];
        if (line == null)
        {
            Debug.LogError($"[IntroDialog] Baris dialog ke-{currentLine + 1} kosong.", this);
            return;
        }

        DisplayCharacterName(line.characterName);

        dialogueText.text = line.text ?? string.Empty;

        if (portraitImage != null)
        {
            Sprite linePortrait = GetPortraitForCharacter(line.characterName);
            portraitImage.sprite = linePortrait != null ? linePortrait : fallbackPortrait;
            portraitImage.enabled = linePortrait != null || fallbackPortraitWasEnabled;
            portraitImage.preserveAspect = true;
        }

        if (nextButton != null)
        {
            bool isStartLine = currentLine == lines.Count - 1;
            TMP_Text buttonLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
            if (buttonLabel != null)
                buttonLabel.text = isStartLine ? "Mulai" : "Lanjut";

            Sprite buttonSprite = isStartLine && startButtonImage != null
                ? startButtonImage.sprite
                : nextButtonSprite;
            if (nextButtonImage != null && buttonSprite != null)
                nextButtonImage.sprite = buttonSprite;
        }
    }

    private void DisplayCharacterName(string characterName)
    {
        string normalizedName = characterName != null ? characterName.Trim() : string.Empty;
        bool isCleofolia = string.Equals(normalizedName, "Cleofolia", StringComparison.OrdinalIgnoreCase);
        bool isVillageElder = string.Equals(normalizedName, "Tetua Desa", StringComparison.OrdinalIgnoreCase);
        bool isGameSystem = string.Equals(normalizedName, "Panduan", StringComparison.OrdinalIgnoreCase);
        bool showCleofoliaImage = isCleofolia && cleofoliaNameImage != null && cleofoliaNameImage.sprite != null;
        bool showElderImage = isVillageElder && villageElderNameImage != null && villageElderNameImage.sprite != null;

        if (cleofoliaNameImage != null)
            cleofoliaNameImage.gameObject.SetActive(showCleofoliaImage);
        if (villageElderNameImage != null)
            villageElderNameImage.gameObject.SetActive(showElderImage);

        if (gameSystemNameText != null)
        {
            gameSystemNameText.gameObject.SetActive(isGameSystem);
            gameSystemNameText.text = isGameSystem ? characterName ?? string.Empty : string.Empty;
        }

        if (characterNameText != null)
        {
            bool showText = !showCleofoliaImage && !showElderImage
                && (!isGameSystem || gameSystemNameText == null);
            characterNameText.enabled = showText;
            characterNameText.text = showText ? characterName ?? string.Empty : string.Empty;
        }
    }

    private Sprite GetPortraitForCharacter(string characterName)
    {
        return characterName switch
        {
            "Cleofolia" => MainPortrait,
            "Cleofolia " => MainPortrait2,
            "Cleofolia  " => MainPortrait3,
            "Tetua Desa" => villageElderPortrait,
            "Panduan" => guidePortrait,
            _ => null
        };
    }

    private void AutoAssignUI()
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            string normalizedName = NormalizeName(child.name);
            if (cleofoliaNameImage == null && normalizedName == "charactername")
                cleofoliaNameImage = child.GetComponent<Image>();
            else if (villageElderNameImage == null
                && (normalizedName == "charactername(1)" || normalizedName == "charactername1"))
                villageElderNameImage = child.GetComponent<Image>();

            if (gameSystemNameText == null && normalizedName == "charactername(2)")
                gameSystemNameText = child.GetComponent<TMP_Text>();

            if (characterNameText == null && normalizedName == "charactername")
                characterNameText = child.GetComponent<TMP_Text>();
            else if (dialogueText == null && normalizedName == "dialoguetext")
                dialogueText = child.GetComponent<TMP_Text>();
            else if (portraitImage == null && (normalizedName.Contains("portrait") || normalizedName.Contains("potrait")))
                portraitImage = child.GetComponent<Image>();
            else if (introBackground == null && normalizedName.StartsWith("background"))
                introBackground = child.GetComponent<Image>();
            else if (nextButton == null && normalizedName.StartsWith("next"))
                nextButton = child.GetComponent<Button>();
            else if (skipButton == null && normalizedName.StartsWith("skip"))
                skipButton = child.GetComponent<Button>();
        }

        if (nextButton == null || skipButton == null)
            Debug.LogWarning("[IntroDialog] Tombol Next/Skip tidak ditemukan otomatis. Hubungkan referensinya di Inspector.", this);
    }

    private static string NormalizeName(string value)
    {
        return string.IsNullOrEmpty(value)
            ? string.Empty
            : value.Trim().Replace(" ", string.Empty).ToLowerInvariant();
    }
}

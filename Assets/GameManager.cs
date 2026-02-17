using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region DATOVÉ STRUKTURY
[System.Serializable]
public class StrategemData
{
    public string Name;
    public string code;
    public int difficulty;
    public Sprite icon;
}

[System.Serializable]
public class StrategemListWrapper
{
    public StrategemData[] strategems;
}

public enum Gamemode { Practice, Blitz, Memory }
#endregion

public class GameManager : MonoBehaviour
{ // <--- TATO ZÁVORKA JE KLÍÈOVÁ!

    #region 1. PROMÌNNÉ A NASTAVENÍ
    [Header("Knihovna obtížnosti")]
    public List<StrategemData> easyList = new List<StrategemData>();
    public List<StrategemData> mediumList = new List<StrategemData>();
    public List<StrategemData> hardList = new List<StrategemData>();
    private List<StrategemData> activeList;

    [Header("UI Barvy")]
    public Color selectedColor = Color.green;
    public Color normalColor = Color.white;

    [Header("Tlacitka")]
    public UnityEngine.UI.Button btnPractice, btnBlitz, btnMemory;
    public UnityEngine.UI.Button btnEasy, btnMedium, btnHard;
    private UnityEngine.UI.Button lastModeBtn;
    private UnityEngine.UI.Button lastDiffBtn;

    [Header("UI Reference - Hlavní")]
    public TextAsset jsonFile;
    public TextMeshProUGUI instructionsText;
    public TextMeshProUGUI topBarText;
    public GameObject mainMenuPanel;
    public GameObject endScreen;
    public TextMeshProUGUI finalStatsText;
    public GameObject restartButton;
    public UnityEngine.UI.Image strategemIconDisplay;

    [Header("UI Reference - Statistiky & Slidery")]
    public Slider strategemCountSlider;
    public TextMeshProUGUI sliderValueText;
    public TextMeshProUGUI easyCountDisplay;
    public TextMeshProUGUI mediumCountDisplay;
    public TextMeshProUGUI hardCountDisplay;

    [Header("GameObject")]
    public GameObject PFB_LimitSliderWrapp;
    public GameObject BlitzTimerWrapper;
    public GameObject PFB_GameMannagerWrappe;

    [Header("Blitz UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI timerText;
    public UnityEngine.UI.Slider timerSlider;

    [Header("Zvuky")]
    public AudioSource audioSource;
    public AudioClip clickSound;
    public AudioClip successSound;
    public AudioClip failSound;

    [Header("Stav Hry")]
    public Gamemode currentMode;
    public enum Difficulty { Easy, Medium, Hard }
    public Difficulty currentDifficulty;
    public int maxStrategems = 20;
    public float blitzTimer = 60f;
    public TextMeshProUGUI countdownText;

    private int score = 0;
    private int missCount = 0;
    private int completedCount = 0;
    private int currentIndex = 0;
    private float totalTime = 0f;
    private bool isRunning = false;
    private string currentCombination = "";
    private string currentStrategemName;
    private string currentDifficultyName = "";
    #endregion

    #region 2. START A INICIALIZACE
    private void Start()
    {
        LoadStrategemsFromJSON();
        AktualizujUIElementy();
        ResetUIPanelu();
    }

    private void AktualizujUIElementy()
    {
        
        if (easyCountDisplay != null) easyCountDisplay.text = easyList.Count.ToString();
        if (mediumCountDisplay != null) mediumCountDisplay.text = mediumList.Count.ToString();
        if (hardCountDisplay != null) hardCountDisplay.text = hardList.Count.ToString();
    }
    public void OnSliderChanged()
    {
        if (strategemCountSlider != null)
        {
            maxStrategems = Mathf.RoundToInt(strategemCountSlider.value);
            //aktualizace v textu UI
            if (sliderValueText != null) 
            {
                sliderValueText.text = maxStrategems.ToString();
            }

            Debug.Log("Limit strategemu nastaven na: " + maxStrategems);
        }
    }
    private void ResetUIPanelu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (endScreen != null) endScreen.SetActive(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        isRunning = false;
        if (instructionsText != null) instructionsText.text = "";
    }
    #endregion

    #region 3. MENU LOGIKA (TLAÈÍTKA)
    void HighlightButton(UnityEngine.UI.Button newBtn, ref UnityEngine.UI.Button lastBtn)
    {
        if (newBtn == null) return;

        // Pokud už bylo nìjaké tlaèítko vybrané, vrátíme mu bílou barvu
        if (lastBtn != null)
        {
            lastBtn.image.color = normalColor;
        }

        // Novì vybrané tlaèítko obarvíme (napø. na zeleno)
        newBtn.image.color = selectedColor;

        // Uložíme si toto tlaèítko jako "poslední vybrané" pro pøíštì
        lastBtn = newBtn;
    }
    public void NastavPractice() 
    {
        currentMode = Gamemode.Practice; 
        HighlightButton(btnPractice, ref lastModeBtn);
        topBarText.gameObject.SetActive(true);
        PFB_LimitSliderWrapp.gameObject.SetActive(true);
        BlitzTimerWrapper.gameObject.SetActive(false);
        scoreText.gameObject.SetActive(false);
        if (strategemCountSlider != null) strategemCountSlider.interactable = true;
        Debug.Log("Mód nastaven na: Practice"); 
    }
    public void NastavBlitz() 
    { currentMode = Gamemode.Blitz;
      HighlightButton(btnBlitz, ref lastModeBtn);
        PFB_LimitSliderWrapp.gameObject.SetActive(false);
        BlitzTimerWrapper.gameObject.SetActive(true);
        topBarText.gameObject.SetActive(false);
        scoreText.gameObject.SetActive(true);
        if (strategemCountSlider != null) strategemCountSlider.interactable = false;
        Debug.Log("Mód nastaven na: Blitz"); 
    }
    public void NastavMemory() 
    {
        currentMode = Gamemode.Memory;
        HighlightButton(btnMemory, ref lastModeBtn);
        topBarText.gameObject.SetActive(true);
        PFB_LimitSliderWrapp.gameObject.SetActive(true);
        BlitzTimerWrapper.gameObject.SetActive(false);
        scoreText.gameObject.SetActive(false);
        if (strategemCountSlider != null) strategemCountSlider.interactable = true;
        Debug.Log("Mód nastaven na: Memory");
    }
    public void StartGameWithDifficulty(int diffIndex)
    {
        Debug.Log(">>> KLIKNUTO NA OBTÍŽNOST: " + diffIndex);

        // 1. Kontrola dat
        if (easyList.Count == 0 && mediumList.Count == 0 && hardList.Count == 0)
        {
            Debug.Log("Data jsou prázdná, zkouším naèíst JSON...");
            LoadStrategemsFromJSON();
        }

        // 2. Kontrola textových polí (pokud chybí, hra by spadla - tohle nás varuje)
        if (instructionsText == null) { Debug.LogError("CHYBÍ: Instructions Text v Inspectoru!"); return; }
        if (mainMenuPanel == null) { Debug.LogError("CHYBÍ: Main Menu Panel v Inspectoru!"); return; }

        // 3. Nastavení stavu
        isRunning = false;
        totalTime = 0f;
        completedCount = 0;
        currentIndex = 0;
        currentCombination = "";
        score = 0;
        blitzTimer = 60f;

        currentDifficulty = (Difficulty)diffIndex;
        UpdateActiveList();

        Debug.Log("Aktivní seznam má poèet položek: " + activeList.Count);

        if (activeList.Count > 0)
        {
            mainMenuPanel.SetActive(false);
            Debug.Log("Vypínám menu, spouštím odpoèet...");
            StopAllCoroutines();
            StartCoroutine(PlayCountdown());
        }
        else
        {
            Debug.LogError("HRA NESTARTUJE: Aktivní seznam je prázdný! Zkontroluj JSON nebo index obtížnosti.");
        }
        PFB_GameMannagerWrappe.gameObject.SetActive(false);
    }

    public void ExitGame()
    {
        Debug.Log("Vypínám hru...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void RestartToMenu()
    {
        if (strategemCountSlider != null) strategemCountSlider.gameObject.SetActive(true);
        ResetUIPanelu();
        ClearGameUI();
        if (scoreText != null) scoreText.text = "Skóre: 0";
        if (timerText != null) timerText.text = "Èas: 60s";
        if (restartButton != null) restartButton.SetActive(false);
        if (topBarText != null) topBarText.text = "Strategems: 0/ " + maxStrategems;
        PFB_GameMannagerWrappe.gameObject.SetActive(true);
    }
    public void BackToMenu() 
    {
        ClearGameUI();
        RestartToMenu();

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (instructionsText != null) instructionsText.text = "";
        if (endScreen != null) endScreen.SetActive(false);
        if (BlitzTimerWrapper != null) BlitzTimerWrapper.gameObject.SetActive(false);
        PFB_GameMannagerWrappe.gameObject.SetActive(true);
    }

    // cistici sekvence pro BackToMenu/Restart
    void ClearGameUI()
    {
        StopAllCoroutines();
        isRunning=false;

        if (strategemIconDisplay != null) 
        {
            strategemIconDisplay.gameObject.SetActive(false);
        }

        if (BlitzTimerWrapper != null)
        {
            BlitzTimerWrapper.SetActive(false);
        }
        if (timerSlider != null) 
        {
            timerSlider.value = 0;
        }
    }


    #endregion

    #region 4. HERNÍ UPDATE & VSTUPY
    private void Update()
    {
        if (!isRunning) return;

        HandleBlitzTimer();
        totalTime += Time.deltaTime;
        UpdateTopBar();
        HandleInput();
    }

    private void HandleInput()
    {
        if (Input.anyKeyDown)
        {
            if (string.IsNullOrEmpty(currentCombination)) return;
            string input = Input.inputString.ToUpper().Trim();
            if (input.Length == 0) return;

            char pressedKey = input[0];
            char requiredKey = char.ToUpper(currentCombination[currentIndex]);

            if (pressedKey == requiredKey) HandleCorrectKey();
            else if ("WASD".Contains(pressedKey.ToString())) HandleWrongKey();
        }
    }
    #endregion

    #region 5. VIZUÁLY A GENEROVÁNÍ
    void UpdateVisuals(string name, bool isError = false, bool isNew = false)
    {
        // --- 1. LOGIKA PRO VELKÝ OBRÁZEK (IKONU) ---
        if (isNew)
        {
            string cesta = "Icons/" + name;
            Debug.Log("Hledám obrázek na cestì: " + cesta); // <--- Tohle nám v Console vypíše pøesný název

            Sprite loadedIcon = Resources.Load<Sprite>(cesta);

            if (loadedIcon != null && strategemIconDisplay != null)
            {
                Debug.Log("ÚSPÌCH: Obrázek nalezen pro: " + name);
                strategemIconDisplay.sprite = loadedIcon;
                strategemIconDisplay.gameObject.SetActive(true);
            }
            else
            {
                if (loadedIcon == null)
                {
                    Debug.LogWarning("CHYBA: Obrázek pro '" + name + "' nebyl nalezen ve složce Resources/Icons!");
                }

                if (strategemIconDisplay != null)
                {
                    strategemIconDisplay.gameObject.SetActive(false);
                }
            }
        }

        // --- 2. LOGIKA PRO TEXTOVÝ NÁZEV A ŠIPKY ---
        // Pokud se ikona zobrazuje, mùžeme jméno z textu vynechat, nebo ho tam nechat jako podnadpis
        string visualText = "";

        // Pokud ikona NEEXISTUJE nebo je vypnutá, vypíšeme název textem
        if (strategemIconDisplay == null || !strategemIconDisplay.gameObject.activeSelf)
        {
            visualText = "<size=150%>" + name.ToUpper() + "</size>\n\n";
        }
        else
        {
            // Pokud ikona existuje, dáme tam jen mezeru/øádek pøed šipky
            visualText = "\n";
        }

        for (int i = 0; i < currentCombination.Length; i++)
        {
            char arrow = char.ToUpper(currentCombination[i]);
            string baseLetter = arrow.ToString();
            string finalName = "";

            if (currentMode == Gamemode.Memory)
            {
                if (i < currentIndex) finalName = baseLetter + "_y";
                else if (i == currentIndex && isError) finalName = baseLetter + "_r";
                else finalName = "empty";
            }
            else
            {
                if (i < currentIndex) finalName = baseLetter + "_y";
                else finalName = baseLetter + "_w";
            }

            if (finalName != "empty")
                visualText += "<sprite=\"" + finalName + "\" name=\"" + finalName + "\"> ";
            else
                visualText += "<size=200%>   </size>";
        }

        instructionsText.text = visualText;
    }

    void GenerateStrategems()
    {
        if (activeList == null || activeList.Count == 0) return;

        int randomIndex = Random.Range(0, activeList.Count);
        StrategemData selected = activeList[randomIndex];
        currentCombination = selected.code;
        currentStrategemName = selected.Name;
        currentIndex = 0;

        if (instructionsText != null) instructionsText.gameObject.SetActive(true);
        UpdateVisuals(currentStrategemName, false, true);

        if (currentMode == Gamemode.Memory) Invoke("HidenArrows", 0.7f);
    }
    #endregion

    #region 6. LOGIKA KLÁVES A POMOCNÉ FUNKCE
    void HandleCorrectKey()
    {
        currentIndex++;
        PlaySound(clickSound);
        UpdateVisuals(currentStrategemName, false);

        if (currentIndex >= currentCombination.Length)
        {
            PlaySound(successSound);
            score++;
            if (scoreText != null) scoreText.text = "Skóre: " + score;

            completedCount++;
            currentIndex = 0;
            UpdateTopBar();

            // --- ROZDÌLENÍ LOGIKY ---

            if (currentMode == Gamemode.Blitz)
            {
                // V Blitzu generujeme poøád dál, dokud nevyprší èas (který hru vypne jinde)
                GenerateStrategems();
            }
            else
            {
                // V Practice a Memory kontrolujeme limit ze Slideru
                if (completedCount < maxStrategems)
                {
                    GenerateStrategems();
                }
                else
                {
                    // Dosažen limit ze slideru -> Konec hry
                    isRunning = false;
                    ShowFinalReport();
                    if (instructionsText != null) instructionsText.text = "";
                }
            }
        }
    }

    void HandleWrongKey()
    {
        currentIndex = 0;
        missCount++;
        PlaySound(failSound);
        if (currentMode == Gamemode.Memory)
        {
            UpdateVisuals(currentStrategemName, true);
            CancelInvoke("HidenArrows");
            Invoke("HidenArrows", 0.5f);
        }
        else UpdateVisuals(currentStrategemName);
    }

    void HandleBlitzTimer()
    {
        if (currentMode == Gamemode.Blitz)
        {
            blitzTimer -= Time.deltaTime;
            if (timerText != null) timerText.text = "èas: " + Mathf.CeilToInt(blitzTimer) + "s";
            if (timerSlider != null) timerSlider.value = blitzTimer;
            if (blitzTimer <= 0) EndGame();
        }
    }

    void PlaySound(AudioClip clip) { if (clip != null && audioSource != null) audioSource.PlayOneShot(clip); }

    public void UpdateActiveList()
    {
        if (currentDifficulty == Difficulty.Easy)
        {
            activeList = easyList;
            currentDifficultyName = "EASY";
        }
        else if (currentDifficulty == Difficulty.Medium)
        {
            activeList = mediumList;
            {
                currentDifficultyName = "Medium";
            }
        }
        else 
        {
            activeList = hardList;
            currentDifficultyName = "Hard";
        }

        
    }

    void HidenArrows() { if (currentMode == Gamemode.Memory) UpdateVisuals(currentStrategemName, false); }

    public void EndGame() { isRunning = false; ShowFinalReport(); }
    #endregion

    #region 7. JSON A KOROUTINY
    void LoadStrategemsFromJSON()
    {
        if (jsonFile == null) return;
        StrategemListWrapper data = JsonUtility.FromJson<StrategemListWrapper>(jsonFile.text);
        if (data != null && data.strategems != null)
        {
            easyList.Clear(); mediumList.Clear(); hardList.Clear();
            foreach (StrategemData s in data.strategems)
            {
                if (s.difficulty == 0) easyList.Add(s);
                else if (s.difficulty == 1) mediumList.Add(s);
                else if (s.difficulty == 2) hardList.Add(s);
            }
        }
    }

    System.Collections.IEnumerator PlayCountdown()
    {
        if (countdownText == null) yield break;
        countdownText.gameObject.SetActive(true);
        for (int i = 3; i > 0; i--) { countdownText.text = i.ToString(); yield return new WaitForSeconds(1f); }
        countdownText.text = "START!";
        yield return new WaitForSeconds(0.5f);
        countdownText.gameObject.SetActive(false);
        isRunning = true;
        GenerateStrategems();
    }
    #endregion

    #region 8. REPORTY A UI
    void UpdateTopBar()
    {
        if (topBarText != null)
        {
            float avg = (completedCount > 0) ? (totalTime / completedCount) : 0;
            topBarText.text = "HOTOVO: " + completedCount + "/" + maxStrategems + " | AVG: " + avg.ToString("F2") + "s";
        }
    }

    void ShowFinalReport()
    {
        if (endScreen == null) return;
        endScreen.SetActive(true);
        if (restartButton != null) restartButton.SetActive(true);
        if (instructionsText != null) instructionsText.gameObject.SetActive(false);

        float avg = (completedCount > 0) ? totalTime / completedCount : 0f;
        string reportText = "<color=#FFFF00><size=120%>VÝSLEDEK MISE</size></color>\n";
        reportText += "OBTÍŽNOST: " + currentDifficultyName + "\n------------------------------\n";

        if (currentMode == Gamemode.Blitz) reportText += "DOSAŽENÉ SKÓRE: <color=#FFFF00>" + score + "</color>\nÈASOVÝ LIMIT: 60s\n";
        else reportText += "CELKOVÝ ÈAS: " + totalTime.ToString("F2") + "s\n";

        reportText += "SPLNÌNO: " + completedCount + " ks\nŠpatnì: " + missCount + " ks\n";
        reportText += "PRÙMÌR: <color=#FFFF00>" + avg.ToString("F2") + "s/ks</color>";
        if (finalStatsText != null) finalStatsText.text = reportText;
    }
    #endregion
}
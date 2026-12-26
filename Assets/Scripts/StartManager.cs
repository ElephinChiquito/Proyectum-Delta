using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Orquesta el arranque del programa. Cadena de dependencias (cada paso necesita el anterior):
/// 1) PermanentData -> VariablesLoader (carga/crea los datos permanentes)
/// 2) FolderPicker -> PermanentData (elegir la carpeta de objetos y guardarla)
/// 3) CustomObjectsLoader (corrutina que carga los modelos de esa carpeta)
/// 4) GeneradorDeEscena3D.EsperarCargaYUsar (listas de nombres + sala inicial)
/// 5) ChatSample.StartChatSample (prompt de la IA y lista de objetos)
/// </summary>
// NOTA: varios campos tienen el mismo nombre que su tipo (por ejemplo "ClickMenu" y "ChatSample" son GameObject,
// mientras "clickMenu" y "chatSample" son los scripts). Compila, pero confunde: conviene nombrar los GameObject
// con sufijo (clickMenuGO, chatSampleGO...).
// NOTA: con [SerializeField] public sobra uno de los dos; basta "public" o "[SerializeField] private".
public class StartManager : MonoBehaviour
{
    #region Referencias (Inspector)

    // ---------- Scripts ----------
    public ChatSample chatSample;
    public GeneradorDeEscena3D generador;
    public FlyCamera cam;
    [SerializeField] public LanguageButton languageButton;
    [SerializeField] public ClickMenu clickMenu;
    [SerializeField] public RoomSorroundings roomSorroundings;
    [SerializeField] public TutorialPopUp tutorialPopUp;

    // ---------- Pantallas y objetos de la UI ----------
    [SerializeField] public Canvas tutorialScreen;
    [SerializeField] public GameObject tutorialScreen1;
    [SerializeField] public GameObject LoadingScreen;
    [SerializeField] public GameObject Crosshair;
    [SerializeField] public GameObject Tutorial;
    [SerializeField] public GameObject CanvasChat;
    [SerializeField] public GameObject ChatSample;
    [SerializeField] public GameObject AuxiliaryMenu;
    [SerializeField] public GameObject ClickMenu;
    [SerializeField] public GameObject RoomList;
	[SerializeField] private Camera camFotos;
	[SerializeField] private Transform posicionFoto;
	[SerializeField] private CrearObjetosGrid crearObjetosGrid;
	[SerializeField] private GameObject sitioDeFotografias;
	

    #endregion

    // True cuando el usuario pulsa el botón de elegir carpeta (o si ya la había elegido antes)
    private bool buttonPressedFolderPick = false;

    #region Unity

    void Start()
    {
		GeneradorDeEscena3D.escenaInicialCargada = false;
        // ---- Estado inicial de las pantallas ----
        // La cámara se desactiva mientras se cargan los datos permanentes: FlyCamera.Update usa
        // VariablesLoader.Data, que hasta LoadOrCreate es null. Se reactiva justo después.
        cam.transform.root.gameObject.SetActive(false);
        tutorialScreen1.SetActive(true);
        LoadingScreen.SetActive(true);
        Crosshair.SetActive(true);
        CanvasChat.SetActive(true);
        ChatSample.SetActive(true);
        AuxiliaryMenu.SetActive(false);
        ClickMenu.SetActive(false);
        Tutorial.SetActive(true);
        RoomList.SetActive(true);

        // ---- Paso 1: datos permanentes ----
        VariablesLoader.LoadOrCreate();
        cam.transform.root.gameObject.SetActive(true);

        // ---- Paso 2: carpeta de objetos ----
		if (!Directory.Exists(VariablesLoader.Data.folderPath))
		{
			Debug.LogWarning("La carpeta de objetos ya no existe");

			VariablesLoader.Data.folderPicked = false;
			VariablesLoader.Data.folderPath = Application.persistentDataPath;
			VariablesLoader.Save();
		}
		
        buttonPressedFolderPick = VariablesLoader.Data.folderPicked;
        if (!buttonPressedFolderPick)
            StartCoroutine(DoTutorial());   // primera vez: esperar a que pulse el botón
        else
        {
            tutorialScreen.gameObject.SetActive(false);
            Step2();                        // ya tenía carpeta: seguir directamente
        }

        // Mostrar el tutorial solo si no se ha completado.
        // (Va después de crear VariablesLoader.)
        if (!VariablesLoader.Data.tutorialPlayed)
            Tutorial.SetActive(true);
        else Tutorial.SetActive(false);

        // ---- Inicializar el resto de componentes (también dependen de VariablesLoader) ----
        languageButton.StartLanguage();
        tutorialPopUp.StartTutorialPopUp();
        clickMenu.StartClickMenu();

        // NOTA: "Start" es un método de Unity que se llama solo; aquí además se llama a mano,
        // así que se ejecuta dos veces. Conviene renombrarlo (por ejemplo, Init), como ya haces con StartFlyCamera.
        roomSorroundings.Start();
        Debug.Log("RoomSorroundings must have started by now");
        roomSorroundings.setSorroundingRoom(VariablesLoader.Data.roomNumber);
    }

    #endregion

    #region Pasos del arranque

    /// <summary>
    /// Espera (un frame cada vez) a que se pulse el botón de elegir carpeta y entonces sigue con el paso 2.
    /// </summary>
    // NOTA: en vez de esperar con un bucle, OnFolderPickButtonPressed podría llamar directamente a Step2.
    private IEnumerator DoTutorial()
    {
        // Bucle que espera a que la variable cambie
        while (!buttonPressedFolderPick)
        {
            yield return null; // espera un frame
        }
        // Continúa después de la pulsación
        Debug.Log("Botón pulsado, continúa el tutorial");
        tutorialScreen.gameObject.SetActive(false);
        Step2();
    }

    /// <summary>Lo llama el botón de la pantalla de bienvenida (OnClick) para continuar.</summary>
    public void OnFolderPickButtonPressed()
    {
        buttonPressedFolderPick = true;
    }

    /// <summary>
    /// Pide la carpeta (si hace falta), la muestra en la UI, inicia la cámara y lanza la carga de objetos.
    /// </summary>
    void Step2()
    {
        FolderPicker.InitializeForGettingFolderPath();
        FolderPicker.DisplayPathOnText();
        cam.StartFlyCamera();

        StartCoroutine(LoadThenStartSystems());
    }

    /// <summary>
    /// Carga los objetos personalizados y, cuando acaba, inicia los sistemas que dependen de ellos
    /// (generador de escenas y prompt de la IA).
    /// </summary>
    private IEnumerator LoadThenStartSystems()
    {
        // NOTA: GameObject.Find por nombre es frágil (si cambias el nombre en la jerarquía, falla)
        // y lento. Mejor referencias [SerializeField] a la barra y al texto.
        CustomObjectsLoader.loadingBar = GameObject.Find("LoadingBar").GetComponent<Slider>();
        CustomObjectsLoader.loadingText = GameObject.Find("LoadingText").GetComponent<TextMeshProUGUI>();

		if (VariablesLoader.Data.freeCamera)
		{
			sitioDeFotografias.SetActive(true);
			CustomObjectsLoader.ConfigurePhoto(camFotos, posicionFoto);
		}

        yield return StartCoroutine(CustomObjectsLoader.LoadAllCustomObjectsCoroutine());

        // Esperamos explícitamente a que isLoadingComplete se active.
        // NOTA: si la carga termina antes de ponerlo a true (carpeta inexistente), aquí se espera para siempre.
        while (!CustomObjectsLoader.isLoadingComplete)
            yield return null;
        Debug.Log("Carga completa confirmada. Iniciando sistemas dependientes..." + string.Join(", ", CustomObjectsLoader.prefabCache));

		if (VariablesLoader.Data.freeCamera)
		{
			crearObjetosGrid.Initialize();
			// Ocultar el sitio de fotografias
			sitioDeFotografias.SetActive(false);
		}

        // Generador: listas de nombres y sala inicial
        yield return StartCoroutine(generador.EsperarCargaYUsar());

        // Prompt y lista de objetos para la IA
        chatSample.StartChatSample();
		LoadingScreen.SetActive(false);
    }

    #endregion
}
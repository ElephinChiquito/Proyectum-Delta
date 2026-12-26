using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Collections.Generic;
using Dummiesman;
using System.Linq;
using GLTFast;
using TMPro;
using UnityEngine.Rendering;

// En un futuro me gustaria juntar esto con los objetos prefabs
// Porque esto ya hace 

/// <summary>
/// Carga los modelos 3D personalizados de la carpeta externa del usuario (.obj + .mtl, .glb y .gltf)
/// y los guarda como prefabs desactivados en una caché (prefabCache).
/// Genera las fotos de todos los objetos para el creador de objetos 3D
/// GeneradorDeEscena3D los instancia a partir de esa caché; ChatSample usa sus nombres para el prompt de la IA.
/// <para/>
/// Cada modelo se procesa así: ResizeObjects (tamaño entre 1 y 2.5) -> CenterObjects (centrado en X/Z y apoyado
/// en Y=0, dentro de un padre nuevo) -> AddCollider (MeshCollider convexo) -> SetActive(false) -> a la caché.
/// <para/>
/// Tercer paso de la cadena de arranque (ver StartManager).
/// </summary>
public class CustomObjectsLoader : MonoBehaviour
{
    #region Estado

    // NOTA: [SerializeField] no tiene efecto en un campo static; se puede quitar.
    /// <summary>Carpeta raíz de los modelos (se copia de VariablesLoader al empezar la carga).</summary>
    [SerializeField] public static string DirectoryName;

    /// <summary>Prefabs ya cargados (desactivados). Compartida con GeneradorDeEscena3D y ChatSample.</summary>
    public static List<GameObject> prefabCache = new List<GameObject>();

    /// <summary>True cuando termina la carga. Los demás sistemas esperan a que sea true.</summary>
    public static bool isLoadingComplete = false;

    /// <summary>Barra de progreso de la pantalla de carga (la asigna StartManager).</summary>
    public static Slider loadingBar;
    /// <summary>Texto de progreso de la pantalla de carga (lo asigna StartManager).</summary>
    public static TextMeshProUGUI loadingText;
	/// <summary>
	/// Imagenes para el creador de objetos
	/// </summary>
	public static Dictionary<string, Texture2D> dicObjetoImagenes = new Dictionary<string, Texture2D>();

	private static Camera camFotos;
	private static Transform posicionFoto;

	public static void ConfigurePhoto(Camera cam, Transform pos)
	{
		camFotos = cam;
		posicionFoto = pos;
	}


    #endregion

    #region Carga

    // NOTA: este método no se usa en los scripts que me has pasado (StartManager llama directamente
    // a LoadAllCustomObjectsCoroutine). Si no lo usa nadie más, se puede borrar.
    public static System.Collections.IEnumerator StartCustomObjectsLoader(MonoBehaviour caller)
    {
        yield return caller.StartCoroutine(LoadAllCustomObjectsCoroutine());
    }

    /// <summary>
    /// Corrutina principal. Orden de la carga:
    /// 1) .obj + .mtl de cada subcarpeta (síncrono: no cede frames);
    /// 2) .glb/.gltf dentro de subcarpetas;
    /// 3) .glb sueltos en la carpeta raíz;
    /// 4) .gltf sueltos en la carpeta raíz.
    /// Al terminar activa isLoadingComplete y oculta la pantalla de carga.
    /// </summary>
    public static System.Collections.IEnumerator LoadAllCustomObjectsCoroutine()
    {
        prefabCache.Clear();

		// Borrar fotos al cambiar de escena
		foreach (Texture2D foto in dicObjetoImagenes.Values)
		{
			Destroy(foto);
		}
		dicObjetoImagenes.Clear();

        isLoadingComplete = false;

        DirectoryName = VariablesLoader.Data.folderPath;

        string ruta = DirectoryName;

        // NOTA IMPORTANTE: si la carpeta no existe se sale SIN poner isLoadingComplete = true.
        // StartManager y GeneradorDeEscena3D esperan a ese flag en un bucle, así que el juego se quedaría
        // en la pantalla de carga para siempre. Habría que marcarlo a true (con la caché vacía) o avisar al usuario.
        if (!Directory.Exists(ruta))
        {
            Debug.LogError("La carpeta no existe: " + ruta);
            yield break;
        }

        // ---------- Contadores para la barra de progreso ----------
        // NOTA: "total" cuenta todos los archivos (en cualquier profundidad), pero abajo solo se carga
        // el primero de cada subcarpeta. Por eso la barra puede no llegar al final por sí sola (se fuerza a 1 al acabar).
        int totalObjs = Directory.GetFiles(ruta, "*.obj", SearchOption.AllDirectories).Length;
        int totalGLTFs = Directory.GetFiles(ruta, "*.glb", SearchOption.AllDirectories).Length +
                        Directory.GetFiles(ruta, "*.gltf", SearchOption.AllDirectories).Length;
        int total = totalObjs + totalGLTFs;
        int current = 0;

        string[] todosLosGLB = Directory.GetFiles(ruta, "*.glb", SearchOption.AllDirectories);
        string[] todosLosGLTF = Directory.GetFiles(ruta, "*.gltf", SearchOption.AllDirectories);
        string[] todosLosArchivos = todosLosGLB.Concat(todosLosGLTF).ToArray();
        int counter = 0;

        // =====================================================================
        // 1) OBJ + MTL (un modelo por subcarpeta)
        // =====================================================================
        foreach (string folder in Directory.GetDirectories(ruta))
        {
            string[] archivoArray = Directory.GetFiles(folder, "*.obj", SearchOption.AllDirectories);

            if (archivoArray.Length == 0)
                continue; // sin .obj: saltar a la siguiente carpeta

            string archivo = archivoArray[0];
            string[] mtlPathArray = Directory.GetFiles(folder, "*.mtl", SearchOption.AllDirectories);

            // NOTA: si no hay .mtl se salta la carpeta entera, así que el "else" de más abajo
            // (CreateObjectWithOutMTL) nunca se ejecuta: es código muerto. O se quita el "continue"
            // para que los .obj sin material salgan en gris, o se borra la rama else.
            if (mtlPathArray.Length == 0)
                continue;

            string mtlPath = mtlPathArray[0];

            GameObject tempObject = null;

            if (File.Exists(mtlPath))
            {
                // Con material: buscar las texturas en la carpeta del .obj y en "Textures" / "images"
                string objFolderPath = Path.GetDirectoryName(archivo);

                var objLoader = new OBJLoader();
                var mtlLoader = new MTLLoader();
                mtlLoader.SearchPaths.Clear();
                mtlLoader.SearchPaths.Add(objFolderPath);
                mtlLoader.SearchPaths.Add(Path.Combine(objFolderPath, "Textures"));
                mtlLoader.SearchPaths.Add(Path.Combine(objFolderPath, "images"));
                mtlLoader.SearchPaths.Add(string.Empty);
                var materials = mtlLoader.Load(mtlPath);
                objLoader.Materials = materials;
                tempObject = objLoader.Load(archivo);
            }
            else
            {
                tempObject = CreateObjectWithOutMTL(archivo, tempObject);
            }

            if (tempObject != null)
            {
                ResizeObjects(tempObject);
                tempObject = CenterObjects(tempObject);
                AddCollider(tempObject);
                tempObject.SetActive(false);
                prefabCache.Add(tempObject);

				if (VariablesLoader.Data.freeCamera)
				{
					Texture2D foto = TakePhotoTexture2D(Instantiate(tempObject));
					dicObjetoImagenes.Add(tempObject.name, foto);
				}

                current++;
                if (loadingBar != null)
                {
                    loadingBar.value = (float)current / total;
                    if (loadingText != null)
                        loadingText.text = $"Loading Objects: {current}/{total}";
                }
            }

            // Depuración: avisar de carpetas sin ningún modelo en su nivel superior
            if (!Directory.GetFiles(folder, "*.obj").Any() &&
                !Directory.GetFiles(folder, "*.glb").Any() &&
                !Directory.GetFiles(folder, "*.gltf").Any())
            {
                Debug.Log($"Carpeta sin modelos detectada: {folder}");
            }

            
			yield return null; // opcional, permite que Unity actualice la UI/frame
        }

        Debug.Log("Carga completa de modelos OBJ");

        // =====================================================================
        // 2) GLB / GLTF dentro de subcarpetas (un modelo por subcarpeta)
        // =====================================================================

		// Quitar las animaciones en gltfast
		var settings = new ImportSettings {	AnimationMethod = AnimationMethod.None };

        foreach (string folder in Directory.GetDirectories(ruta))
        {
            string glbGltf = null;
            string[] glbs = Directory.GetFiles(folder, "*.glb", SearchOption.AllDirectories);
            if (glbs.Length > 0)
            {
                glbGltf = glbs[0];
            }
            else
            {
                string[] gltfs = Directory.GetFiles(folder, "*.gltf", SearchOption.AllDirectories);
                if (gltfs.Length > 0)
                {
                    glbGltf = gltfs[0];
                }
            }

            // Un .gltf necesita su .bin al lado; si falta, se omite
            if (!string.IsNullOrEmpty(glbGltf) && Path.GetExtension(glbGltf).ToLower() == ".gltf")
            {
                string binExpected = Path.Combine(Path.GetDirectoryName(glbGltf), Path.GetFileNameWithoutExtension(glbGltf) + ".bin");
                if (!File.Exists(binExpected))
                {
                    Debug.LogWarning($"Falta el archivo .bin para: {glbGltf}, se omite.");
                    continue;
                }
            }

            if (glbGltf != null)
            {
                Debug.Log($"Archivo 3D encontrado ({counter + 1}/{todosLosArchivos.Length}): {glbGltf}");

                counter++;

                // GLTFast carga de forma asíncrona: esperar cediendo frames
                // NOTA: GltfImport tiene Dispose() para liberar memoria; aquí no se llama.
                var gltf = new GltfImport();
                var loadTask = gltf.Load(glbGltf, settings);
                while (!loadTask.IsCompleted)
                    yield return null;

				
                if (loadTask.Result)
                {
                    GameObject tempObject = new GameObject(Path.GetFileNameWithoutExtension(glbGltf));
                    var instTask = gltf.InstantiateMainSceneAsync(tempObject.transform);
                    while (!instTask.IsCompleted)
                        yield return null;

                    ResizeObjects(tempObject);
                    tempObject = CenterObjects(tempObject);
                    AddCollider(tempObject);
                    tempObject.SetActive(false);
                    prefabCache.Add(tempObject);

					if (VariablesLoader.Data.freeCamera)
					{
						Texture2D foto = TakePhotoTexture2D(Instantiate(tempObject));
						dicObjetoImagenes.Add(tempObject.name, foto);
					}

                    Debug.Log("Modelo cargado y almacenado en caché: " + glbGltf);

                    current++;
                    if (loadingBar != null)
                    {
                        loadingBar.value = (float)current / total;
                        if (loadingText != null)
                            loadingText.text = $"Loading Objects: {current}/{total}";
                    }
                }
                else
                {
                    Debug.LogWarning("Error al cargar modelo glTF: " + glbGltf);
                }

                yield return null; // opcional, permite que Unity actualice la UI/frame
            }
        }

        // =====================================================================
        // 3) GLB sueltos en la carpeta raíz (sin subcarpeta)
        // NOTA: los bloques 2, 3 y 4 repiten casi el mismo código (cargar -> instanciar -> Resize/Center/Collider -> caché
        // -> barra). Se puede extraer a un método auxiliar tipo CargarGltf(string ruta) y llamarlo desde los tres sitios.
        // =====================================================================
        string[] glbExteriores = Directory.GetFiles(ruta, "*.glb", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < glbExteriores.Length; i++)
        {
            string glbExt = glbExteriores[i];
            Debug.Log($"Archivo 3D encontrado ({counter + 1}/{todosLosArchivos.Length}): {glbExt}");

            counter++;

            var gltf = new GltfImport();
            var loadTask = gltf.Load(glbExt, settings);
            while (!loadTask.IsCompleted)
                yield return null;

			
            if (loadTask.Result)
            {
                GameObject tempObject = new GameObject(Path.GetFileNameWithoutExtension(glbExt));
                var instTask = gltf.InstantiateMainSceneAsync(tempObject.transform);
                while (!instTask.IsCompleted)
                    yield return null;

                ResizeObjects(tempObject);
                tempObject = CenterObjects(tempObject);
                AddCollider(tempObject);
                tempObject.SetActive(false);
                prefabCache.Add(tempObject);

				// Foto
				if (VariablesLoader.Data.freeCamera)
				{
					Texture2D foto = TakePhotoTexture2D(Instantiate(tempObject));
					dicObjetoImagenes.Add(tempObject.name, foto);
				}

                Debug.Log("Modelo cargado y almacenado en caché: " + glbExt);

                current++;
                if (loadingBar != null)
                {
                    loadingBar.value = (float)current / total;
                    if (loadingText != null)
                        loadingText.text = $"Loading Objects: {current}/{total}";
                }
            }
            else
            {
                Debug.LogWarning("Error al cargar modelo glb: " + glbExt);
            }

            yield return null; // opcional, permite que Unity actualice la UI/frame
        }

        // =====================================================================
        // 4) GLTF sueltos en la carpeta raíz (sin subcarpeta)
        // NOTA: a diferencia del bloque 2, aquí no se comprueba que exista el .bin.
        // =====================================================================
        string[] gltfExteriores = Directory.GetFiles(ruta, "*.gltf", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < gltfExteriores.Length; i++)
        {
            string gltfExt = gltfExteriores[i];
            Debug.Log($"Archivo 3D encontrado ({counter + 1}/{todosLosArchivos.Length}): {gltfExt}");

            counter++;

            var gltf = new GltfImport();
            var loadTask = gltf.Load(gltfExt, settings);
            while (!loadTask.IsCompleted)
                yield return null;

			Debug.Log("Importacion terminada: " + gltfExt);

            if (loadTask.Result)
            {
                GameObject tempObject = new GameObject(Path.GetFileNameWithoutExtension(gltfExt));
                var instTask = gltf.InstantiateMainSceneAsync(tempObject.transform);
                while (!instTask.IsCompleted)
                    yield return null;

				ResizeObjects(tempObject);

				tempObject = CenterObjects(tempObject);

				AddCollider(tempObject);
                tempObject.SetActive(false);
                prefabCache.Add(tempObject);

				// Foto
				if (VariablesLoader.Data.freeCamera)
				{
					Texture2D foto = TakePhotoTexture2D(Instantiate(tempObject));
					dicObjetoImagenes.Add(tempObject.name, foto);
				}

                Debug.Log("Modelo cargado y almacenado en caché: " + gltfExt);

                current++;
                if (loadingBar != null)
                {
                    loadingBar.value = (float)current / total;
                    if (loadingText != null)
                        loadingText.text = $"Loading Objects: {current}/{total} current: {tempObject.name}";
                }
            }
            else
            {
                Debug.LogWarning("Error al cargar modelo glTF: " + gltfExt);
            }

            yield return null; // opcional, permite que Unity actualice la UI/frame
        }

        Debug.Log("Carga completa de modelos glTF/GLB. Voy a poner isLoadingComplete = true");

        // ---------- Fin: barra al 100% y ocultar la pantalla de carga ----------
        if (loadingBar != null)
        {
            loadingBar.value = 1f;
            if (loadingText != null)
                loadingText.text = "Carga completada";
        }
		if (VariablesLoader.Data.freeCamera)
			yield return GenerateInternalPhotos();

        isLoadingComplete = true;
    }

	/// <summary>
	/// Esto es solo para las imagenes de los objetos prefab no custom
	/// </summary>
	/// <returns></returns>
	private static System.Collections.IEnumerator GenerateInternalPhotos()
	{

		GameObject[] objetos = Resources.LoadAll<GameObject>("Objetos3D");
		foreach(GameObject prefab in objetos)
		{
			if (dicObjetoImagenes.ContainsKey(prefab.name))
            	continue;

			Texture2D foto = TakePhotoTexture2D(Instantiate(prefab));

			dicObjetoImagenes.Add(prefab.name, foto);

			yield return null;
		}
	}

    #endregion

    #region Procesado de modelos

    /// <summary>
    /// Carga un .obj SIN material y le pone un material gris de URP/Lit.
    /// </summary>
    /// <param name="direccion">Ruta del archivo .obj.</param>
    /// <param name="go">Se sobrescribe enseguida: el parámetro no aporta nada y se podría eliminar.</param>
    // NOTA: Shader.Find puede devolver null en una build si el shader no está incluido en el proyecto
    // (se "recorta" al compilar). Añade el shader a "Always Included Shaders" o usa una referencia al material.
    public static GameObject CreateObjectWithOutMTL(string direccion, GameObject go)
    {
        go = new OBJLoader().Load(direccion);

        Material defaultMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        defaultMaterial.color = Color.gray; // se pueden usar otros tonos

        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            rend.material = defaultMaterial;
        }

        return go;
    }

    /// <summary>
    /// Añade un MeshCollider convexo a cada parte del modelo que tenga malla (MeshFilter o SkinnedMeshRenderer).
    /// Convexo porque así funciona con Rigidbody (agarrar objetos en modo alumno), aunque aproxima la forma real.
    /// </summary>
    static void AddCollider(GameObject iniGo)
    {
        int total = 0;
        int conMalla = 0;

        foreach (Transform t in iniGo.transform.root.GetComponentsInChildren<Transform>())
        {
            total++;
            GameObject go = t.gameObject;

            // Caso MeshFilter
            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                MeshCollider mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;
                conMalla++;
                continue;
            }

            // Caso SkinnedMeshRenderer
            SkinnedMeshRenderer smr = go.GetComponent<SkinnedMeshRenderer>();
            if (smr != null && smr.sharedMesh != null)
            {
                MeshCollider mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = smr.sharedMesh;
                mc.convex = true;
                conMalla++;
            }
        }

        Debug.Log($"Total de objetos: {total}, con Mesh (MeshFilter o Skinned): {conMalla}");
    }

    /// <summary>
    /// Centra el modelo en X/Z y lo apoya en el suelo (Y = 0). Para eso lo mete dentro de un padre nuevo
    /// situado en el origen, que conserva el nombre original; el modelo pasa a llamarse "nombre(Child)".
    /// </summary>
    /// <returns>El padre nuevo (es el que se guarda en la caché y el que se instancia luego).</returns>
    static GameObject CenterObjects(GameObject go)
    {
        GameObject root = go.transform.root.gameObject;
        var renderers = root.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("No hay renderers en: " + root.name);
            return go;
        }

        // Caja que engloba todas las mallas del modelo
        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            combinedBounds.Encapsulate(renderers[i].bounds);

        float bottomY = combinedBounds.min.y;
        float centerX = combinedBounds.center.x;
        float centerZ = combinedBounds.center.z;

        // Mover el modelo para que su centro (X/Z) quede en el origen y su base en Y = 0
        Vector3 offset = new Vector3(-centerX, -bottomY, -centerZ);
        root.transform.position += offset;

        // Padre en el origen con el nombre original (el que se compara con el "type" del JSON)
        GameObject parent000 = new GameObject(root.name);
        root.name = root.name + "(Child)";
        parent000.transform.position = Vector3.zero;
        root.transform.SetParent(parent000.transform, true);

        Debug.Log("Objeto centrado en X/Z y colocado al suelo Y=0: " + parent000.name);
        return parent000;
    }

    /// <summary>
    /// Escala el modelo para que su lado mayor mida entre 1 y 2.5 unidades.
    /// </summary>
    static void ResizeObjects(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        foreach (var r in renderers)
            b.Encapsulate(r.bounds);

        float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);

        float maxSize = 2.5f;
        float minSize = 1.0f;
        if (largest > maxSize)
        {
            float factor = maxSize / largest;
            go.transform.localScale *= factor;
        }
        if (largest < minSize)
        {
            float factor = minSize / largest;
            go.transform.localScale *= factor;
        }
    }

    #endregion

	#region Captura de fotos 2D

	private static Texture2D TakePhotoTexture2D(GameObject go)
	{
		go.transform.SetPositionAndRotation(posicionFoto.position, posicionFoto.rotation);
		Debug.Log(go.name + " - Activando modelo");
		go.SetActive(true);

		RenderTexture rt = camFotos.targetTexture;

		var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest();
		request.destination = rt;

		Debug.Log(go.name + " - Renderizando");
		UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camFotos, request);
		Debug.Log(go.name + " - Renderizado terminado");

		// Copiar la foto
		RenderTexture anterior = RenderTexture.active;
		RenderTexture.active = rt;

		Texture2D foto = new Texture2D
			(rt.width, rt.height, TextureFormat.RGBA32, false);

		Debug.Log(go.name + " - Copiando pixeles");
		foto.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
		foto.Apply();
		Debug.Log(go.name + " - Fotografia terminada");

		RenderTexture.active = anterior;

		// Fin
		go.SetActive(false);
		Destroy(go);

		return foto;
	}

	#endregion
}
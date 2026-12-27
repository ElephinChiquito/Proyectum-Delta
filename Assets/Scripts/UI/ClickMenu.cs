using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menú que se abre al hacer clic en un objeto en modo editor. Permite moverlo, escalarlo, rotarlo,
/// borrarlo y activar/desactivar sus físicas, con botones o con los atajos de FlyCamera.
/// <para/>
/// Modo RELATIVO: los ejes se adaptan al lado desde el que mira la cámara (región norte/este/sur/oeste),
/// de forma que "W" siempre aleja el objeto de la cámara. Modo ABSOLUTO: ejes fijos del mundo.
/// </summary>
public class ClickMenu : MonoBehaviour
{
	#region Campos

	// ---------- Referencias (Inspector) ----------
	[SerializeField] FlyCamera flyCamera;
	[SerializeField] GameObject NPCDialogBox;
	[SerializeField] TMP_InputField NPCText;
	[SerializeField] TextMeshProUGUI title;
	[SerializeField] Camera cam;
	[SerializeField] TextMeshProUGUI movementModeButton;
	[SerializeField] TextMeshProUGUI holdModeButton;
	[SerializeField] Toggle toggle;
	[SerializeField] GameObject physicsToggle;
	[SerializeField] TextMeshProUGUI PedestalText;
	[SerializeField] TextMeshProUGUI TestText;
	[SerializeField] GameObject TestInfo;
	[SerializeField] GameObject PedestalInfo;

	// ---------- Estado ----------
	/// <summary>Objeto seleccionado (la raíz del objeto clicado).</summary>
	private GameObject go;

	/// <summary>True = ejes relativos a la cámara; false = ejes del mundo.</summary>
	public bool relativeMovementMode;
	/// <summary>True = mantener la tecla repite el movimiento; false = un movimiento por pulsación.</summary>
	public bool holdMovementMode;
	/// <summary>Distancia que se mueve el objeto en cada paso.</summary>
	public float movementSensibility;

	// Lado desde el que se mira el objeto: "north", "west", "south" o "east"
	// NOTA: un enum sería más seguro que un string (un typo en un case no daría error).
	string region;
	PhysicsVariable pv;

	#endregion

	#region Inicio y selección

	/// <summary>
	/// Carga las preferencias guardadas (modo relativo/absoluto y mantener/no mantener) y pone los textos de los botones.
	/// La llama StartManager cuando los datos permanentes ya están cargados.
	/// </summary>
	public void StartClickMenu()
	{
		// Preferencias permanentes de VariablesLoader
		relativeMovementMode = VariablesLoader.Data.movementType.Equals("relative");
		holdMovementMode = VariablesLoader.Data.movementHold.Equals("hold");
		movementSensibility = 0.5f;

		if (relativeMovementMode)
			VariablesLoader.ChangeAccordingToLanguage(movementModeButton, "Relative", "Relativo");
		else
			VariablesLoader.ChangeAccordingToLanguage(movementModeButton, "Absolute", "Absoluto");

		if (holdMovementMode)
			VariablesLoader.ChangeAccordingToLanguage(holdModeButton, "Hold", "Mantener");
		else
			VariablesLoader.ChangeAccordingToLanguage(holdModeButton, "Not Hold", "No Mantener");
	}

	/// <summary>
	/// Selecciona el objeto a editar: lee sus físicas, pone su nombre como título y calcula
	/// desde qué región (norte/este/sur/oeste) lo está mirando la cámara.
	/// </summary>
	public void SelectGO(GameObject go)
	{
		this.go = go;

		// Apagar infos
		ShowNPCDialog(false);
		TestInfo.SetActive(false);
		PedestalInfo.SetActive(false);

		// Estado del toggle de físicas (solo los objetos con PhysicsVariable lo tienen)
		pv = go.GetComponent<PhysicsVariable>();
		if (pv != null) { toggle.SetIsOnWithoutNotify(pv.GetValue()); }
		else { Debug.Log("No tiene physics variable"); }

		// Título: el nombre sin "(Clone)".
		// NOTA: Substring con "- 7" (longitud de "(Clone)") falla si el nombre no termina en "(Clone)".
		// name.Replace("(Clone)", "") es más seguro.
		title.text = go.transform.root.name.Substring(0, go.transform.root.name.Length - 7);

		// ---- Región desde la que mira la cámara (norte, sur, este, oeste) ----
		// Vector del objeto a la cámara en el plano XZ
		Vector2 objectToCam = new Vector2(cam.transform.position.x - go.transform.position.x, cam.transform.position.z - go.transform.position.z);
		float camAngle = Mathf.Atan2(objectToCam.y, objectToCam.x) * Mathf.Rad2Deg;

		// Realmente el norte está en Z+ porque no se pensó al principio; esto es solo un apaño.
		camAngle -= 90;
		if (camAngle < 0) camAngle += 360;

		// NOTA: Atan2 mide el ángulo desde el eje X. Si usaras Mathf.Atan2(x, z) (desde Z, como una brújula)
		// no harían falta el "- 90" ni el intercambio de este/oeste. Por lo que veo, "west" para 45-135 no está
		// al revés: la región es el lado donde está la cámara, y con la cámara en X negativo el lado es el oeste.
		if (camAngle >= 0 && camAngle <= 45)
		{
			region = "north";
		}
		else if (camAngle > 45 && camAngle <= 135)
		{
			region = "west"; // no sé por qué pero tiene que estar así, porque si no queda al revés
		}
		else if (camAngle > 135 && camAngle <= 225)
		{
			region = "south";
		}
		else if (camAngle > 225 && camAngle <= 315)
		{
			region = "east";
		}
		else
		{
			region = "north";
		}
		Debug.Log("region = " + region + " camAngle = " + camAngle + "º objectToCam = " + objectToCam);

		// Condición del tutorial
		TutorialPopUp.SetFirstTimeClickMenuOpenTrue();


		// Bloque para comprobar las actividades y su info
		if (go.CompareTag("Activity"))
		{
			TestActivity testActivity = go.GetComponentInChildren<TestActivity>();
			if(testActivity != null)
			{
				TestInfo.SetActive(true);
				// Codigo para si es actividad test
				TestText.SetText($"Test Questions:");
				List<String> questions = testActivity.GetQuestionsList();

				foreach(string s in questions)
				{
					TestText.SetText(TestText.text + $"\n {s}");
				}
			}

			PedestalActivity pedestalActivity = go.GetComponentInChildren<PedestalActivity>();
			if(pedestalActivity != null)
			{
				// Codigo para si es actividad pedestal
				PedestalInfo.SetActive(true);
				PedestalText.SetText($"Object Selected:\n  {pedestalActivity.getObjectiveName().Replace("(Clone)", "").Trim()}");
			}

		}
	}

	#endregion

	#region Movimiento

	// NOTA: MoveX, MoveZ, RotateX y RotateZ repiten el mismo "switch" de región. Se puede calcular una sola vez
	// la rotación de la región (0º, 90º, 180º o 270º en Y) y aplicarla al desplazamiento, en vez de un switch por método.

	/// <summary>Mueve el objeto en X (izquierda/derecha respecto a la cámara en modo relativo).</summary>
	public void MoveX(float x)
	{
		if (relativeMovementMode)
		{
			switch (region)
			{
				case "north":
					go.transform.position += new Vector3(-x, 0, 0);
					break;
				case "west":
					go.transform.position += new Vector3(0, 0, -x);
					break;
				case "south":
					go.transform.position += new Vector3(x, 0, 0);
					break;
				case "east":
					go.transform.position += new Vector3(0, 0, x);
					break;
			}
		}
		else
			go.transform.position = go.transform.position + new Vector3(x, 0, 0);
	}

	/// <summary>Mueve el objeto en Y (arriba/abajo). Igual en ambos modos.</summary>
	public void MoveY(float y) { go.transform.position = go.transform.position + new Vector3(0, y, 0); }

	/// <summary>Mueve el objeto en Z (acercar/alejar de la cámara en modo relativo).</summary>
	public void MoveZ(float z)
	{
		if (relativeMovementMode)
		{
			switch (region)
			{
				case "north":
					go.transform.position += new Vector3(0, 0, -z);
					break;
				case "west":
					go.transform.position += new Vector3(z, 0, 0);
					break;
				case "south":
					go.transform.position += new Vector3(0, 0, z);
					break;
				case "east":
					go.transform.position += new Vector3(-z, 0, 0);
					break;
			}
		}
		else
			go.transform.position = go.transform.position + new Vector3(0, 0, z);
	}

	#endregion

	#region Modos y sensibilidad (botones)

	/// <summary>Alterna entre movimiento relativo y absoluto, y lo guarda como preferencia permanente.</summary>
	// NOTA: el nombre empieza en minúscula; el resto de métodos públicos usa PascalCase.
	public void changeMovementMode()
	{
		if (relativeMovementMode)
		{
			relativeMovementMode = false;
			VariablesLoader.Data.movementType = "absolute";
			VariablesLoader.Save();
			VariablesLoader.ChangeAccordingToLanguage(movementModeButton, "Absolute", "Absoluto");
		}
		else
		{
			relativeMovementMode = true;
			VariablesLoader.Data.movementType = "relative";
			VariablesLoader.Save();
			VariablesLoader.ChangeAccordingToLanguage(movementModeButton, "Relative", "Relativo");
		}
	}

	/// <summary>Alterna entre mantener la tecla y una pulsación por paso, y lo guarda como preferencia permanente.</summary>
	public void changeHoldMode()
	{
		if (holdMovementMode)
		{
			holdMovementMode = false;
			VariablesLoader.Data.movementHold = "not hold";
			VariablesLoader.Save();
			VariablesLoader.ChangeAccordingToLanguage(holdModeButton, "Not Hold", "No Mantener");
		}
		else
		{
			VariablesLoader.Data.movementHold = "hold";
			VariablesLoader.Save();
			holdMovementMode = true;
			VariablesLoader.ChangeAccordingToLanguage(holdModeButton, "Hold", "Mantener");
		}
	}

	/// <summary>Cambia la distancia por paso (lo llama el slider de sensibilidad).</summary>
	public void setSensibility(float sensibility)
	{
		movementSensibility = sensibility;
	}

	#endregion

	#region Escala y rotación

	/// <summary>Escala el objeto de forma uniforme: multiplica por (1 + x).</summary>
	public void Scale(float x) { go.transform.localScale = go.transform.localScale + new Vector3(go.transform.localScale.x * x, go.transform.localScale.y * x, go.transform.localScale.z * x); }

	/// <summary>Gira alrededor del eje X (relativo a la cámara en modo relativo).</summary>
	public void RotateX(float x)
	{
		if (relativeMovementMode)
		{
			switch (region)
			{
				case "north":
					go.transform.Rotate(-x, 0, 0);
					break;
				case "west":
					go.transform.Rotate(0, 0, -x);
					break;
				case "south":
					go.transform.Rotate(x, 0, 0);
					break;
				case "east":
					go.transform.Rotate(0, 0, x);
					break;
			}
		}
		else
			go.transform.Rotate(x, 0, 0);
	}

	/// <summary>Gira alrededor del eje vertical (igual en ambos modos).</summary>
	public void RotateY(float y) { go.transform.Rotate(0, y, 0); }

	/// <summary>Gira alrededor del eje Z (relativo a la cámara en modo relativo).</summary>
	// NOTA: FlyCamera no tiene ninguna tecla asignada a esta rotación; solo se puede usar desde un botón.
	public void RotateZ(float z)
	{
		if (relativeMovementMode)
		{
			switch (region)
			{
				case "north":
					go.transform.Rotate(0, 0, -z);
					break;
				case "west":
					go.transform.Rotate(-z, 0, 0);
					break;
				case "south":
					go.transform.Rotate(0, 0, z);
					break;
				case "east":
					go.transform.Rotate(z, 0, 0);
					break;
			}
		}
		else
			go.transform.Rotate(0, 0, z);
	}

	/// <summary>Quita toda la rotación del objeto.</summary>
	public void ResetRotation() { go.transform.rotation = Quaternion.identity; }

	/// <summary>Devuelve la escala del objeto a 1.</summary>
	public void ResetScale() { go.transform.localScale = Vector3.one; }

	#endregion

	#region Borrar, cerrar y UI

	/// <summary>Borra el objeto seleccionado y cierra el menú.</summary>
	public void Delete() { flyCamera.DestroyWithClickMenu(go); Unlock(); }

	/// <summary>Cierra el menú (FlyCamera bloquea el cursor y guarda la escena) y avisa al tutorial.</summary>
	public void Unlock()
	{
		flyCamera.UnlockAllForClickMenu();
		TutorialPopUp.SetFirstTimeClickMenuClosedTrue();
	}

	/// <summary>Muestra u oculta el cuadro con el diálogo del NPC.</summary>
	public void ShowNPCDialog(bool x) { NPCDialogBox.SetActive(x); }

	/// Cambiar el texto de un npc a mano
	public void SetNPCDialog(string IFText)
	{
		if(go != null)
		{
			NpcDialog npc = go.GetComponent<NpcDialog>();
			if(npc != null)
			{
				IFText = IFText.TrimEnd();

				if (IFText.Length > 0 && !IFText.EndsWith("."))
				{
					IFText += ".";
				}

				npc.SetDialogo(IFText);
			}
		}
	}

	/// <summary>Muestra u oculta el toggle de físicas.</summary>
	public void ShowPhysicsToggle(bool x) { physicsToggle.SetActive(x); }

	/// <summary>Escribe el texto del diálogo del NPC en el cuadro.</summary>
	public void SetNPCDialogBox(string x) { NPCText.SetTextWithoutNotify(x); }

	#endregion

	#region Físicas

	/// <summary>
	/// Activa o desactiva las físicas del objeto seleccionado (lo llama el toggle).
	/// Solo cambia el valor guardado en PhysicsVariable; el efecto real se aplica al generar la sala en modo alumno.
	/// </summary>
	public void SetPhysics(bool x)
	{
		if (pv != null)
		{
			Debug.Log("Cambiando las fisicas a " + go.name + " | pv = " + x);
			pv.SetValue(x);
		}
		else
			Debug.LogError("Error, no hay Physics Variable en el gameobject seleccionado.");
	}

	#endregion
}
using System;
using UnityEngine;

// NOTA: JsonUtility NO es polimórfico: si deserializa un campo de tipo "Activity",
// solo rellena los campos de Activity y pierde los de las subclases (questions, objectiveGo...).
// Por eso Escena3D.Cargar lee la actividad con wrappers de cada tipo concreto.
// Consecuencia: cada actividad nueva obliga a tocar Escena3D (nuevo wrapper + nuevo case).

/// <summary>
/// Clase base de todas las actividades educativas. Una actividad es un Objeto3D
/// (tiene posición, escala, rotación...) con datos extra que añade cada subclase.
/// Una sala tiene como máximo UNA actividad.
/// </summary>
[Serializable]
public class Activity : Objeto3D
{
    /// <summary>Constructor vacío (necesario para JsonUtility).</summary>
    public Activity() : base() {}

    // Constructores genéricos que simplemente reenvían a Objeto3D (menos ruido visual en las subclases)

    public Activity(string type, Vector3Data position, float scale, bool physics)
    : base(type, position, scale, physics)
    {}

    public Activity(string type, Vector3Data position, float scale, string rotation, bool physics)
    : base(type, position, scale, rotation, physics)
    {}

    public Activity(string type, Vector3Data position, float scale, Vector3Data rotation, bool physics)
    : base(type, position, scale, rotation, physics)
    {}
}

/// <summary>
/// Datos de la actividad tipo test: una lista de preguntas con 4 opciones (A-D).
/// En el JSON aparece como "activity" con "type": "TestActivity".
/// </summary>
[Serializable]
public class TestActivityData : Activity
{
    /// <summary>Preguntas del test (sin la pregunta inicial "¿Comenzar el test?", que la añade TestActivity).</summary>
    public Pregunta[] questions;

    /// <summary>Nombre del tipo en el JSON. Se usa en Escena3D.Cargar y en GeneradorDeEscena3D.</summary>
    public const string TYPE = "TestActivity";

    /// <summary>Constructor vacío: fija el type automáticamente.</summary>
    public TestActivityData() : base() { type = TYPE; }

    public TestActivityData(Vector3Data position, float scale, bool physics, Pregunta[] questions)
    : base(TYPE, position, scale, physics)
    {
        this.questions = questions;
    }

    /// <summary>Con rotación en texto.</summary>
    public TestActivityData(Vector3Data position, float scale, string rotation, bool physics, Pregunta[] questions)
    : base(TYPE, position, scale, rotation, physics)
    {
        this.questions = questions;
    }

    /// <summary>Con rotación Euler (se convierte a Quaternion).</summary>
    public TestActivityData(Vector3Data position, float scale, Vector3Data rotation, bool physics, Pregunta[] questions)
    : base(TYPE, position, scale, rotation, physics)
    {
        this.questions = questions;
    }
}

/// <summary>
/// Datos de la actividad del pedestal: el jugador busca un objeto y lo coloca en el pedestal.
/// En el JSON aparece como "activity" con "type": "PedestalActivity".
/// </summary>
[Serializable]
public class PedestalActivityData : Activity
{
    /// <summary>Nombre (sin "(Clone)") del objeto de la sala que hay que colocar en el pedestal.</summary>
    public string objectiveGo;

    /// <summary>Nombre del tipo en el JSON.</summary>
    public const string TYPE = "PedestalActivity";

    /// <summary>Constructor vacío: fija el type automáticamente.</summary>
    public PedestalActivityData() : base() { type = TYPE; }

    public PedestalActivityData(Vector3Data position, float scale, bool physics, string objectiveGo)
    : base(TYPE, position, scale, physics)
    {
        this.objectiveGo = objectiveGo;
    }

    /// <summary>Con rotación en texto.</summary>
    public PedestalActivityData(Vector3Data position, float scale, string rotation, bool physics, string objectiveGo)
    : base(TYPE, position, scale, rotation, physics)
    {
        this.objectiveGo = objectiveGo;
    }

    /// <summary>Con rotación Euler (se convierte a Quaternion).</summary>
    public PedestalActivityData(Vector3Data position, float scale, Vector3Data rotation, bool physics, string objectiveGo)
    : base(TYPE, position, scale, rotation, physics)
    {
        this.objectiveGo = objectiveGo;
    }
}
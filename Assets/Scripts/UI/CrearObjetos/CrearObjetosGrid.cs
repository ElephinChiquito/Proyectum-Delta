using UnityEngine;
using System.Collections.Generic;
using System;

public class CrearObjetosGrid : MonoBehaviour
{
	[SerializeField] private BotonCrearObjetoEspecifico prefabBoton;
	[SerializeField] private Transform content;
	private List<BotonCrearObjetoEspecifico> botones = new();

	public void Initialize()
	{
		foreach (var elemento in CustomObjectsLoader.dicObjetoImagenes)
		{
			BotonCrearObjetoEspecifico boton =
				Instantiate(prefabBoton, content);

			boton.Initialize(elemento.Key, elemento.Value);
			botones.Add(boton);
		}
	}

	public void OrdenarYFiltrar(string searchBarText)
	{
		foreach (BotonCrearObjetoEspecifico boton in botones)
        {
            bool coincide = boton.GetNombreObjeto().Contains(
                searchBarText,
                StringComparison.OrdinalIgnoreCase
            );

            boton.gameObject.SetActive(coincide);
        }
	}

	
}
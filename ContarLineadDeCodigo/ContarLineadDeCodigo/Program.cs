using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

class ParteCodigo
{
    public string Nombre;
    public int Metodos;
    public int LineasLogicas;

    public ParteCodigo(string nombre)
    {
        Nombre = nombre;
        Metodos = 0;
        LineasLogicas = 0;
    }
}

class Nodo
{
    public ParteCodigo Dato;
    public Nodo Siguiente;

    public Nodo(ParteCodigo dato)
    {
        Dato = dato;
        Siguiente = null;
    }
}

class ListaEnlazada
{
    private Nodo cabeza;

    public void Agregar(ParteCodigo dato)
    {
        Nodo nuevoNodo = new Nodo(dato);
        if (cabeza == null)
        {
            cabeza = nuevoNodo;
        }
        else
        {
            Nodo actual = cabeza;
            while (actual.Siguiente != null)
            {
                actual = actual.Siguiente;
            }
            actual.Siguiente = nuevoNodo;
        }
    }

    public List<ParteCodigo> ObtenerPartes()
    {
        List<ParteCodigo> partes = new List<ParteCodigo>();
        Nodo actual = cabeza;
        while (actual != null)
        {
            partes.Add(actual.Dato);
            actual = actual.Siguiente;
        }
        return partes;
    }
}

class ContadorLOC
{
    private ListaEnlazada partes;
    private ParteCodigo parteActual;
    private int locEncabezado;
    private int nivelLlavesClase;
    private bool enComentarioBloque;

    public ContadorLOC()
    {
        partes = new ListaEnlazada();
        parteActual = null;
        locEncabezado = 0;
        nivelLlavesClase = 0;
        enComentarioBloque = false;
    }

    public void AnalizarArchivo(string rutaArchivo)
    {
        string[] lineas = File.ReadAllLines(rutaArchivo);
        foreach (string lineaOriginal in lineas)
        {
            ProcesarLinea(lineaOriginal);
        }
    }

    private void ProcesarLinea(string lineaOriginal)
    {
        string limpia = LimpiarComentariosYLiterales(lineaOriginal).Trim();
        if (string.IsNullOrEmpty(limpia))
        {
            return;
        }

        int aperturas = ContarCaracter(limpia, '{');
        int cierres = ContarCaracter(limpia, '}');

        string sinLlaves = limpia.Replace("{", "").Replace("}", "").Trim();
        if (string.IsNullOrEmpty(sinLlaves))
        {
            ActualizarNivelLlaves(aperturas, cierres);
            return;
        }

        int locLinea = 0;

        Match matchClase = Regex.Match(sinLlaves, @"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)");
        if (matchClase.Success)
        {
            string nombreClase = matchClase.Groups[1].Value;
            parteActual = new ParteCodigo(nombreClase);
            partes.Agregar(parteActual);
            nivelLlavesClase = 0;
            locLinea += 1;
        }
        else if (EsDeclaracionMetodo(sinLlaves))
        {
            locLinea += 1;
            if (parteActual != null)
            {
                parteActual.Metodos += 1;
            }
        }
        else
        {
            int palabrasControl = ContarPalabrasControl(sinLlaves);
            locLinea += palabrasControl;

            if (!Regex.IsMatch(sinLlaves, @"\bfor\s*\("))
            {
                locLinea += ContarCaracter(sinLlaves, ';');
            }
        }

        if (parteActual != null)
        {
            parteActual.LineasLogicas += locLinea;
        }
        else
        {
            locEncabezado += locLinea;
        }

        ActualizarNivelLlaves(aperturas, cierres);
    }

    private void ActualizarNivelLlaves(int aperturas, int cierres)
    {
        if (parteActual != null)
        {
            nivelLlavesClase += aperturas - cierres;
            if (nivelLlavesClase <= 0 && cierres > 0)
            {
                parteActual = null;
                nivelLlavesClase = 0;
            }
        }
    }

    private bool EsDeclaracionMetodo(string linea)
    {
        if (parteActual == null || nivelLlavesClase != 1)
        {
            return false;
        }
        if (linea.EndsWith(";") || !linea.Contains("(") || !linea.EndsWith(")"))
        {
            return false;
        }
        if (ContarPalabrasControl(linea) > 0)
        {
            return false;
        }
        return true;
    }

    private int ContarPalabrasControl(string linea)
    {
        MatchCollection coincidencias = Regex.Matches(linea, @"\b(if|for|foreach|while|switch|case)\b");
        return coincidencias.Count;
    }

    private int ContarCaracter(string texto, char objetivo)
    {
        int contador = 0;
        foreach (char c in texto)
        {
            if (c == objetivo)
            {
                contador++;
            }
        }
        return contador;
    }

    private string LimpiarComentariosYLiterales(string linea)
    {
        string resultado = "";
        bool enCadena = false;
        bool enCaracter = false;
        int i = 0;

        while (i < linea.Length)
        {
            if (enComentarioBloque)
            {
                if (i + 1 < linea.Length && linea[i] == '*' && linea[i + 1] == '/')
                {
                    enComentarioBloque = false;
                    i += 2;
                }
                else
                {
                    i++;
                }
            }
            else if (enCadena)
            {
                if (linea[i] == '\\' && i + 1 < linea.Length)
                {
                    i += 2;
                }
                else if (linea[i] == '"')
                {
                    enCadena = false;
                    resultado += "\"\"";
                    i++;
                }
                else
                {
                    i++;
                }
            }
            else if (enCaracter)
            {
                if (linea[i] == '\\' && i + 1 < linea.Length)
                {
                    i += 2;
                }
                else if (linea[i] == '\'')
                {
                    enCaracter = false;
                    resultado += "''";
                    i++;
                }
                else
                {
                    i++;
                }
            }
            else
            {
                if (i + 1 < linea.Length && linea[i] == '/' && linea[i + 1] == '/')
                {
                    break;
                }
                if (i + 1 < linea.Length && linea[i] == '/' && linea[i + 1] == '*')
                {
                    enComentarioBloque = true;
                    i += 2;
                }
                else if (linea[i] == '"')
                {
                    enCadena = true;
                    i++;
                }
                else if (linea[i] == '\'')
                {
                    enCaracter = true;
                    i++;
                }
                else
                {
                    resultado += linea[i];
                    i++;
                }
            }
        }

        return resultado;
    }

    public void MostrarResultados(string nombreArchivo)
    {
        List<ParteCodigo> listaPartes = partes.ObtenerPartes();
        int totalLOC = locEncabezado;
        int totalMetodos = 0;

        Console.WriteLine($"\n=== RESULTADOS CONTEO LOC: {nombreArchivo} ===");
        Console.WriteLine($"Encabezado (directivas using): {locEncabezado} LOC");
        Console.WriteLine("--------------------------------------------------");
        Console.WriteLine($"{"Parte (Clase)",-20} {"Elementos (Métodos)",-22} {"LOC",-10}");
        Console.WriteLine("--------------------------------------------------");

        foreach (ParteCodigo parte in listaPartes)
        {
            Console.WriteLine($"{parte.Nombre,-20} {parte.Metodos,-22} {parte.LineasLogicas,-10}");
            totalLOC += parte.LineasLogicas;
            totalMetodos += parte.Metodos;
        }

        Console.WriteLine("--------------------------------------------------");
        Console.WriteLine($"{"TOTAL ARCHIVO",-20} {totalMetodos,-22} {totalLOC,-10}");
    }
}

class Programa
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== Programa 2 PSP0.1: Contador de Líneas Lógicas de Código (LOC) ===");
        Console.Write("Ingrese la ruta del archivo .cs a analizar: ");
        string ruta = (Console.ReadLine() ?? "").Trim().Trim('"');

        if (!File.Exists(ruta))
        {
            Console.WriteLine("Error: El archivo especificado no existe.");
            return;
        }

        ContadorLOC contador = new ContadorLOC();
        contador.AnalizarArchivo(ruta);
        contador.MostrarResultados(Path.GetFileName(ruta));
    }
}
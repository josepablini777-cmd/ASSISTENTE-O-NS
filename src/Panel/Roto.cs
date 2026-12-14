// c00lgui: [Application]::add_ThreadException → cuando algo falla por dentro, el personaje lo comenta con su frase.
using System;
using System.Collections.Generic;

namespace Exe
{
    public partial class VentanaPanel
    {
        int rotoUltimo = int.MinValue / 2;

        /// Algo se ha roto: se apunta en el registro (eso ya lo hace quien llama) y el personaje lo comenta.
        /// Como mucho una vez cada 15 s, para que un fallo que se repite en cada tick no llene el bocadillo.
        public void AlgoRoto()
        {
            if (IsDisposed || IntroActiva || Environment.TickCount - rotoUltimo < 15000) return;
            rotoUltimo = Environment.TickCount;
            try { Es?.AlRomperse(); } catch (Exception ex) { App.Log("AlRomperse", ex); }
        }
    }

    public partial class Estilo
    {
        // las frases de c00lgui por estilo (las que hacen algo más que hablar lo sobrescriben en su clase)
        static readonly Dictionary<string, (string t, string cara)> frasesRoto = new Dictionary<string, (string, string)>
        {
            ["mew"] = ("*Guillotina se ha comido un error. Lo digiere.*", null),
            ["lobo"] = ("Incidente registrado y contenido, Manager.", "serio"),
            ["mlg"] = ("Lag. Ha sido lag. Yo no fallo.", null),
            ["oeste"] = ("*Le dispara al error. Problema resuelto.*", null),
            ["culto"] = ("Cabra: Algo se ha roto. Ha sido el Cordero.", null),
            ["kaiju"] = ("WMEW 99.9: Una kaiju ha pisado un error. Ya no existe.", null),
            ["zorro"] = ("¡Ups! Algo se ha roto... ¡No he sido yo! ...Bueno, quizá.", "serio"),
            ["pressure"] = ("Algo se ha roto. Lo pondré en oferta.", null),
            ["dod"] = ("*Destroza el error de un zarpazo.*", null),
            ["pizza"] = ("*Algo se ha roto. Kevin le da un mordisco al error.* Arreglado. Sabía a queso azul. PUAJ.", null),
            ["enfosi"] = ("Algo se ha roto. ¿Habrá sido un Enphosian? *Lo mira con desconfianza.*", null),
            ["punk"] = ("Algo se ha roto. No era la guitarra, por una vez. *Toca un acorde para arreglarlo.*", null),
            ["gran"] = ("Algo se ha roto. Un fallo del protocolo. Lo anoto y seguimos.", null),
            ["abismo"] = ("Algo se ha roto. Nnaa. Le pongo una venda y listo.", null),
            ["historia"] = ("Algo se ha roto. *Casi se tropieza con el error.* ¡Uoh! ...lo apunto en el registro de incidencias. Con un dibujito.", null),
            ["arana"] = ("Algo se ha roto, cielo. *Lo envuelve en seda.* Ya está. Lo que no se ve, no existe.", null),
            ["clima"] = ("Algo se ha roto... *Mira a cámara.* Tenemos problemas técnicos. No se vayan. Por favor, no se vayan.", null),
            ["pintor"] = ("Algo se ha roto. *(dibuja una carita asustada)* ¡Yo no he sido! ...bueno, a lo mejor el overclock. Un poco. Perdón.", null),
            ["evil"] = ("ALGO SE HA ROTO. *Evil Scary bota encima del error. El error desaparece. Tú casi también.*", null),
            ["niebla"] = ("Algo se ha roto. Yo no he sido: no puedo tocar nada. *Se pone transparente por si acaso.*", null),
            ["knight"] = ("* Algo se ha roto. * El Knight lo ha cortado. * O igual ya venía roto.", null),
            ["corrupta"] = ("Algo se ha roto. ...vale, igual he sido yo. Un poquito. Es la corrupción, se me escapa.", null),
            ["silix"] = ("Algo se ha roto.", null),
            ["baka"] = ("Neru: algo se ha roto. ha sido miku. BAKA.", null),
            ["todd"] = ("Algo se ha roto. ...No es un bug: es una característica. It just works.", null),
            ["mago"] = ("Ah... un pequeño fallo técnico. ¡Era parte del número! *Tose.*", null),
            ["mathew"] = ("Uy. Algo se ha roto. *Esconde la cara con la cola.*", null),
            ["capo"] = ("Algo se ha roto. Katriel, anótelo. Boris, encuentre al responsable.", null),
            ["tigre"] = ("Ea... algo se ha roto. ¡Ja! No he sido yo. Esta vez.", null),
            ["ojo"] = ("Tsk. Algo se ha roto. ¡LUCIO! ...Ah, que no está. Cojonudo.", null),
            ["boneyard"] = ("*Algo se ha roto. Dybbuk le da un lametazo al error.* ¡Ya está! ...bueno, ahora está roto y pegajoso. Ñe-he-he.", null),
        };

        /// ThreadException de c00lgui: lo que dice (o hace) el personaje cuando algo falla por dentro.
        public virtual void AlRomperse()
        {
            if (frasesRoto.TryGetValue(K.Estilo, out var f)) Decir(f.t, f.cara);
            else Decir("Algo se ha roto. No he sido yo. Creo.");
        }
    }
}

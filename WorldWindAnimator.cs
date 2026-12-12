using UnityEngine;

// Небольшое процедурное покачивание кроны от ветра. Ствол остаётся неподвижным.
public class WorldWindAnimator : MonoBehaviour
{
    Vector3 basePosition; float phase, amplitude, speed;
    void Awake(){ basePosition=transform.localPosition; phase=Random.value*6.28f; amplitude=Random.Range(.035f,.09f); speed=Random.Range(.7f,1.35f); }
    void Update(){ float t=Time.time*speed+phase; transform.localPosition=basePosition+new Vector3(Mathf.Sin(t)*amplitude*.35f,0,Mathf.Cos(t*.83f)*amplitude*.5f); transform.localRotation=Quaternion.Euler(Mathf.Sin(t*.7f)*1.8f,0,Mathf.Cos(t)*2.8f); }
}

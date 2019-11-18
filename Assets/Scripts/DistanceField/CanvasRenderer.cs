using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CanvasRenderer : MonoBehaviour
{
    private Material canvasMaterial;

    // Start is called before the first frame update
    void Start()
    {
        canvasMaterial = GetComponent<MeshRenderer>().material;
        canvasMaterial.mainTexture = Texture2D.blackTexture;
    }

    // Update is called once per frame
    void Update()
    {

    }
}

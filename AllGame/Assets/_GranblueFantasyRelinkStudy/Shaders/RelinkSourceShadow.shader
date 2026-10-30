Shader "GranblueStudy/SourceShadow" {
Properties { _BaseMap("Base",2D)="white"{} _BaseColor("Color",Color)=(1,1,1,1) _Cutoff("Cutoff",Float)=0 _Cull("Cull",Float)=2 }
SubShader { Tags { "RenderPipeline"="UniversalPipeline" } UsePass "Universal Render Pipeline/Lit/ShadowCaster" }
}

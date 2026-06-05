using UnityEngine;

// Лёгкий процедурный «сок» (Фаза 6): короткий всплеск частиц в точке события. Строится
// целиком в коде (URP-партикл с дефолтным материалом), сам себя удаляет. Без внешних ассетов.
public static class Vfx
{
    // Всплеск: вспышка частиц наружу. count — плотность, speed — разлёт, size — радиус искр.
    public static void Burst(Vector3 pos, Color col, int count = 14, float speed = 4f, float size = 0.18f, float life = 0.5f)
    {
        var go = new GameObject("VFX");
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.2f;
        main.loop = false;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = col;
        main.gravityModifier = 0.2f;
        main.maxParticles = count + 4;
        main.stopAction = ParticleSystemStopAction.Destroy; // объект исчезает по завершении

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        var col2 = ps.colorOverLifetime;
        col2.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col2.color = grad;

        // URP-совместимый материал для рендера частиц (иначе — розовый «нет шейдера»).
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null) rend.material = new Material(sh);

        ps.Play();
    }
}

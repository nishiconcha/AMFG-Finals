
using System.Collections.Generic;
using UnityEngine;

// gpu, dot-product, and visibility
public class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Matrix4x4[] batch = new Matrix4x4[MaxBatchSize];

    public InstancedBoxRenderer(Mesh mesh, Material material)
    {
        this.mesh = mesh;
        this.material = material;
    }

    public void Render(List<Matrix4x4> matrices)
    {
        Camera camera = Camera.main;

        for (int i = 0; i < matrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - i);

            for (int j = 0; j < count; j++)
            {
                Matrix4x4 currentMatrix = matrices[i + j];

                if (camera != null && IsOutsideCameraView(currentMatrix, camera))
                {
                    currentMatrix.SetColumn(0, Vector4.zero);
                    currentMatrix.SetColumn(1, Vector4.zero);
                    currentMatrix.SetColumn(2, Vector4.zero);
                }

                batch[j] = currentMatrix;
            }

            Graphics.DrawMeshInstanced(mesh, 0, material, batch, count);
        }
    }

    private bool IsOutsideCameraView(Matrix4x4 matrix, Camera camera)
    {
        Vector3 scale = new Vector3(
            matrix.GetColumn(0).magnitude,
            matrix.GetColumn(1).magnitude,
            matrix.GetColumn(2).magnitude
        );

        // Do not hide large platformss
        if (scale.x > 10f || scale.z > 10f)
            return false;

        Vector3 objectPosition = matrix.GetColumn(3);
        float objectRadius = Vector3.Scale(
            mesh.bounds.extents,
            scale
        ).magnitude;

        Vector3 direction = objectPosition - camera.transform.position;
        float distance = direction.magnitude;

        if (distance <= objectRadius)
            return false;

        if (distance - objectRadius > camera.farClipPlane)
            return true;

        if (distance + objectRadius < camera.nearClipPlane)
            return true;

        direction.Normalize();

        float dotProduct = Vector3.Dot(
            camera.transform.forward,
            direction
        );

        float verticalHalfAngle = camera.fieldOfView * 0.5f;

        float diagonalHalfAngle = Mathf.Atan(
            Mathf.Tan(verticalHalfAngle * Mathf.Deg2Rad) *
            Mathf.Sqrt(1f + camera.aspect * camera.aspect)
        ) * Mathf.Rad2Deg;

        float objectAngle = Mathf.Asin(
            Mathf.Clamp01(objectRadius / distance)
        ) * Mathf.Rad2Deg;

        float allowedAngle = Mathf.Min(
            diagonalHalfAngle + objectAngle,
            179f
        );

        float minimumDot = Mathf.Cos(
            allowedAngle * Mathf.Deg2Rad
        );

        return dotProduct < minimumDot;
    }
}

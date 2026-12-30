using UnityEngine;
using UnityEngine.Rendering;

public class BallLandingIndicator : MonoBehaviour
{
    private const float TableHalfWidth = 0.7625f;
    private const float TableHalfLength = 1.37f;
    private const float BounceHeightOffset = 0.02f;
    private const float SimulationStep = 0.01f;
    private const float PredictionHorizon = 2.5f;
    private const float UpdateInterval = 0.1f;
    private const float MarkerSize = 0.16f;

    private Transform ball;
    private Rigidbody ballRigidbody;
    private AIDifficulty difficulty;
    private float tableHeight;
    private float bounceRestitution;
    private float updateTimer;
    private GameObject markerObject;
    private Mesh markerMesh;
    private Material markerMaterial;
    private MeshRenderer markerRenderer;

    private void Awake()
    {
        CreateMarker();
    }

    private void Update()
    {
        if (!IsPredictionAvailable())
        {
            SetVisible(false);
            updateTimer = 0f;
            return;
        }

        updateTimer -= Time.deltaTime;
        if (updateTimer > 0f)
            return;

        updateTimer = UpdateInterval;

        Vector3 landingPosition;
        if (!TryPredictPlayerLanding(out landingPosition))
            landingPosition = EstimateFallbackLanding();

        markerObject.transform.position = landingPosition;
        SetVisible(true);
    }

    public void Initialize(
        Transform ballTransform,
        AIDifficulty initialDifficulty,
        float surfaceHeight,
        float restitution
    )
    {
        ball = ballTransform;
        ballRigidbody = ball != null ? ball.GetComponent<Rigidbody>() : null;
        tableHeight = surfaceHeight;
        bounceRestitution = restitution;
        SetDifficulty(initialDifficulty);
        updateTimer = 0f;
        SetVisible(false);
    }

    public void SetDifficulty(AIDifficulty newDifficulty)
    {
        difficulty = newDifficulty;
        if (difficulty == AIDifficulty.Hard || difficulty == AIDifficulty.Adaptive)
            SetVisible(false);
    }

    private bool IsPredictionAvailable()
    {
        return difficulty != AIDifficulty.Hard &&
               difficulty != AIDifficulty.Adaptive &&
               Time.timeScale > 0f &&
               markerObject != null &&
               markerRenderer != null &&
               ball != null &&
               ballRigidbody != null &&
               ballRigidbody.linearVelocity.z < 0f;
    }

    private bool TryPredictPlayerLanding(out Vector3 landingPosition)
    {
        landingPosition = Vector3.zero;

        Vector3 predictedPosition = ball.position;
        Vector3 predictedVelocity = ballRigidbody.linearVelocity;
        float bounceHeight = tableHeight + BounceHeightOffset;
        float elapsedTime = 0f;

        while (elapsedTime < PredictionHorizon)
        {
            float delta = Mathf.Min(
                SimulationStep,
                PredictionHorizon - elapsedTime
            );

            bool touchedTable = AIController.SimulateTrajectoryStep(
                ref predictedPosition,
                ref predictedVelocity,
                delta,
                bounceHeight,
                bounceRestitution,
                TableHalfWidth,
                TableHalfLength
            );

            elapsedTime += delta;

            if (!touchedTable)
                continue;

            bool insideTable =
                Mathf.Abs(predictedPosition.x) <= TableHalfWidth &&
                Mathf.Abs(predictedPosition.z) <= TableHalfLength;

            if (!insideTable || predictedPosition.z < 0f)
            {
                landingPosition = ToMarkerPosition(predictedPosition);
                return true;
            }
        }

        return false;
    }

    private Vector3 EstimateFallbackLanding()
    {
        Vector3 position = ball.position;
        Vector3 velocity = ballRigidbody.linearVelocity;
        float gravity = Physics.gravity.y;
        float surfaceHeight = tableHeight + BounceHeightOffset;
        float timeToSurface = 0f;

        if (gravity < -Mathf.Epsilon)
        {
            float discriminant =
                velocity.y * velocity.y -
                2f * gravity * (position.y - surfaceHeight);

            if (discriminant >= 0f)
            {
                float squareRoot = Mathf.Sqrt(discriminant);
                float firstRoot = (-velocity.y - squareRoot) / gravity;
                float secondRoot = (-velocity.y + squareRoot) / gravity;

                if (IsDescendingCrossing(firstRoot, velocity.y, gravity))
                    timeToSurface = firstRoot;
                else if (IsDescendingCrossing(secondRoot, velocity.y, gravity))
                    timeToSurface = secondRoot;
            }
        }

        position += velocity * timeToSurface;
        return ToMarkerPosition(position);
    }

    private static bool IsDescendingCrossing(float time, float verticalVelocity, float gravity)
    {
        return time >= 0f && verticalVelocity + gravity * time <= 0f;
    }

    private Vector3 ToMarkerPosition(Vector3 impactPosition)
    {
        return new Vector3(
            impactPosition.x,
            tableHeight + 0.006f,
            impactPosition.z
        );
    }

    private void CreateMarker()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return;

        markerObject = new GameObject("Ball Landing Indicator");
        markerObject.transform.localScale = new Vector3(
            MarkerSize,
            1f,
            MarkerSize
        );

        MeshFilter meshFilter = markerObject.AddComponent<MeshFilter>();
        markerRenderer = markerObject.AddComponent<MeshRenderer>();

        markerMesh = new Mesh
        {
            name = "Ball Landing Indicator Mesh",
            vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f)
            },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
            normals = new[]
            {
                Vector3.up,
                Vector3.up,
                Vector3.up,
                Vector3.up
            }
        };
        markerMesh.RecalculateBounds();
        meshFilter.sharedMesh = markerMesh;

        markerMaterial = new Material(shader)
        {
            color = new Color(1f, 0.35f, 0.08f, 1f),
            name = "Ball Landing Indicator Material"
        };
        markerRenderer.sharedMaterial = markerMaterial;
        markerRenderer.shadowCastingMode = ShadowCastingMode.Off;
        markerRenderer.receiveShadows = false;
        markerRenderer.lightProbeUsage = LightProbeUsage.Off;
        markerRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        markerRenderer.enabled = false;
    }

    private void SetVisible(bool visible)
    {
        if (markerRenderer != null)
            markerRenderer.enabled = visible;
    }

    private void OnDisable()
    {
        SetVisible(false);
    }

    private void OnDestroy()
    {
        DestroyOwnedObject(markerObject);
        DestroyOwnedObject(markerMaterial);
        DestroyOwnedObject(markerMesh);
    }

    private static void DestroyOwnedObject(Object ownedObject)
    {
        if (ownedObject == null)
            return;

        if (Application.isPlaying)
            Destroy(ownedObject);
        else
            DestroyImmediate(ownedObject);
    }
}

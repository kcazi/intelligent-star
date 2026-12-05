using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;

public class NPC_Controller : MonoBehaviour
{
    public Node currentNode;
    public List<Node> path = new List<Node>();

    public playerMovement player;
    private Enemy enemy;

    public enum StateMachine
    {
        PATROL,
        ENGAGE
    }

    public enum JumpType
    {
        NOJUMP,
        UPJUMP,
        LEFTJUMP,
        RIGHTJUMP
    }

    [Header("Physics Settings")]
    public Rigidbody2D rb;
    private Collider2D col;
    private RaycastHit2D[] hitResults = new RaycastHit2D[5];
    public bool useWorldTagOnly = false; // toggle true for only "World" tagged objects to count as ground

    [Header("Jump Parameters")]
    public Vector2 upJumpForce = new Vector2(0f, 10f);
    public Vector2 leftJumpForce = new Vector2(-3f, 5f);
    public Vector2 rightJumpForce = new Vector2(3f, 5f);

    [Header("Stuck Recovery")]
    public float underNodeRepathDelay = 0.4f; // time aligned on X but wrong Y before repathing
    public float maxTimePerNode = 2.5f;       // fallback timeout if a jump fails or zombie gets snagged
    public float maxNodeHeightAbove = 0.75f;  // ignore overhead platform nodes when snapping to currentNode

    private JumpType currentJumpType = JumpType.NOJUMP;
    private bool isGrounded;
    private bool hasJumpedForCurrentNode = false;
    private float targetSatisfactionRadius = 0.4f;

    private float repathCooldown = 0.5f; // rate to limit A* repathing to
    private float repathCooldownEndTime = 0f;

    private float underNodeTimer = 0f;
    private float nodeProgressTimer = 0f;

    public StateMachine currentState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentState = StateMachine.PATROL;

        if (rb == null) { rb = GetComponent<Rigidbody2D>(); }
        if (col == null) { col = GetComponent<Collider2D>(); }
        enemy = gameObject.GetComponent<Enemy>();

        // fallback for when zombie is placed in scene manually
        if (player == null) { player = FindFirstObjectByType<playerMovement>(); }

        currentNode = FindNearestReachableNode(this.transform.position);
    }

    // Update is called once per frame
    void Update()
    {
        // kills all movement when enemy dies
        if (enemy.isDead)
        {
            Debug.Log("no move bc u die L<OL");
            return;
        }

        if (player == null) return;

        #region player seen interactions
        bool playerSeen = Vector2.Distance(transform.position, player.transform.position) < 1.5f;

        if (!playerSeen && currentState != StateMachine.PATROL)
        {
            currentState = StateMachine.PATROL;
            ForceRepath();
        }
        else if (playerSeen && currentState != StateMachine.ENGAGE)
        {
            currentState = StateMachine.ENGAGE;
            path.Clear();
            currentJumpType = JumpType.NOJUMP;
            hasJumpedForCurrentNode = false;
            underNodeTimer = 0f;
            nodeProgressTimer = 0f;
        }
        #endregion

        if (currentState == StateMachine.PATROL)
        {
            Patrol();
        }
    }

    void FixedUpdate() // physics calculations for moving npc done here, stick to tick rate
    {
        // kills all x movement when enemy dies
        if (enemy.isDead)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            Debug.Log("no move bc u die L<OL");
            return;
        }

        if (player == null) return;

        if (currentState == StateMachine.PATROL)
        {
            DoPath();
        }
        else if (currentState == StateMachine.ENGAGE)
        {
            Engage();
        }

        FaceMovementDirection();
    }

    void FaceMovementDirection()
    {
        // Deadzone prevents rapid flipping when velocity is near zero
        if (Mathf.Abs(rb.linearVelocity.x) > 0.05f)
        {
            float facingSign = Mathf.Sign(rb.linearVelocity.x);
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facingSign;
            transform.localScale = scale;
        }
        else if (currentState == StateMachine.ENGAGE && player != null)
        {
            // Keep facing the player even after stopping in attack range
            float xDiff = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(xDiff) > 0.05f)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * Mathf.Sign(xDiff);
                transform.localScale = scale;
            }
        }
    }

    private Node previousTargetNode;
    void Patrol()
    {
        Node newTargetNode = AStarManager.instance.FindNearestNode(player.transform.position);
        if (newTargetNode == null) return;

        bool targetChanged = newTargetNode != previousTargetNode;
        bool needsNewPath = path.Count == 0 || (targetChanged && Time.time >= repathCooldownEndTime);
        bool midJump = currentJumpType != JumpType.NOJUMP && hasJumpedForCurrentNode;

        if (needsNewPath && !midJump)
        {
            currentNode = FindNearestReachableNode(transform.position);
            List<Node> newPath = AStarManager.instance.GeneratePath(currentNode, newTargetNode);

            if (newPath != null && newPath.Count > 0)
            {
                path = newPath;
                previousTargetNode = newTargetNode;
                repathCooldownEndTime = Time.time + repathCooldown;
                underNodeTimer = 0f;
                nodeProgressTimer = 0f;
                EvaluateJumpType(currentNode, path[0]);
            }
        }
    }

    // If Enemy is close enough to player will just walk to them
    void Engage()
    {
        float xDiff = player.transform.position.x - transform.position.x;

        if (Mathf.Abs(xDiff) > 0.15f)
        {
            float direction = Mathf.Sign(xDiff);
            rb.linearVelocity = new Vector2(direction * enemy.speed, rb.linearVelocity.y);
        }
        else // stop if close enough to player
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    void DoPath()
    {
        if (path.Count > 0)
        {
            Node targetNode = path[0];
            nodeProgressTimer += Time.fixedDeltaTime;

            // 1. Trigger Jump Impulse once when entering a jump segment
            if (currentJumpType != JumpType.NOJUMP)
            {
                if (!hasJumpedForCurrentNode)
                {
                    DoJump(currentJumpType);
                    hasJumpedForCurrentNode = true;
                }
            }
            else // Walk normally when on flat ground or slope
            {
                float direction = Mathf.Sign(targetNode.transform.position.x - transform.position.x);
                rb.linearVelocity = new Vector2(direction * enemy.speed, rb.linearVelocity.y);
            }

            // 2. Separate X and Y proximity checks so vertical height doesn't block node removal
            float xDist = Mathf.Abs(transform.position.x - targetNode.transform.position.x);
            float yDist = Mathf.Abs(transform.position.y - targetNode.transform.position.y);

            // tolerance to account for scaled zombies' variable center point
            float scaledYAllowance = Mathf.Max(1.2f, col.bounds.extents.y + 0.5f);

            if (xDist < targetSatisfactionRadius && yDist < scaledYAllowance)
            {
                currentNode = path[0];
                path.RemoveAt(0);
                underNodeTimer = 0f;
                nodeProgressTimer = 0f;

                if (path.Count > 0)
                {
                    EvaluateJumpType(currentNode, path[0]);
                }
                else
                {
                    currentJumpType = JumpType.NOJUMP;
                }
                return;
            }

            // 3. Desync recovery: aligned on X, mismatched on Y, and settled vertically
            bool settledVertically = Mathf.Abs(rb.linearVelocity.y) < 0.1f;
            if (xDist < targetSatisfactionRadius && yDist >= scaledYAllowance && settledVertically)
            {
                underNodeTimer += Time.fixedDeltaTime;
                if (underNodeTimer >= underNodeRepathDelay)
                {
                    ForceRepath();
                    return;
                }
            }
            else
            {
                underNodeTimer = 0f;
            }

            // 4. Fallback timeout: catches failed jumps or wall snags
            if (nodeProgressTimer >= maxTimePerNode)
            {
                ForceRepath();
            }
        }
        else
        {
            // Stop horizontal motion when path ends
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    void ForceRepath()
    {
        underNodeTimer = 0f;
        nodeProgressTimer = 0f;
        path.Clear();
        currentJumpType = JumpType.NOJUMP;
        hasJumpedForCurrentNode = false;
        currentNode = FindNearestReachableNode(transform.position);
    }

    Node FindNearestReachableNode(Vector3 pos)
    {
        Node bestNode = null;
        float bestScore = float.MaxValue;

        foreach (Node node in AStarManager.instance.NodesInScene())
        {
            float yDiff = node.transform.position.y - pos.y;

            // Skip nodes sitting on a platform above the zombie
            if (yDiff > maxNodeHeightAbove) continue;

            // Heavily penalize vertical difference so same-floor nodes win over overhead/underneath ones
            float xDist = Mathf.Abs(node.transform.position.x - pos.x);
            float yDist = Mathf.Abs(yDiff);
            float score = xDist + (yDist * 5f);

            if (score < bestScore)
            {
                bestScore = score;
                bestNode = node;
            }
        }

        return bestNode != null ? bestNode : AStarManager.instance.FindNearestNode(pos);
    }

    void DoJump(JumpType j)
    {
        // Set linearVelocity directly for precise, repeatable jump trajectories
        switch (j)
        {
            case JumpType.UPJUMP:
                rb.linearVelocity = upJumpForce;
                break;
            case JumpType.LEFTJUMP:
                rb.linearVelocity = leftJumpForce;
                break;
            case JumpType.RIGHTJUMP:
                rb.linearVelocity = rightJumpForce;
                break;
        }
    }

    void EvaluateJumpType(Node source, Node destin)
    {
        hasJumpedForCurrentNode = false;

        // Reduced height difference requirement from 0.5f to 0.2f
        float yDiff = destin.transform.position.y - source.transform.position.y;
        float xDiff = destin.transform.position.x - source.transform.position.x;

        if (yDiff > 0.2f)
        {
            if (xDiff > 0.2f)
            {
                currentJumpType = JumpType.RIGHTJUMP;
            }
            else if (xDiff < -0.2f)
            {
                currentJumpType = JumpType.LEFTJUMP;
            }
            else
            {
                currentJumpType = JumpType.UPJUMP;
            }
        }
        else
        {
            currentJumpType = JumpType.NOJUMP;
        }

        // Debug.Log($"Evaluating segment from {source.name} to {destin.name} | JumpType: {currentJumpType}");
    }
}
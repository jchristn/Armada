"""Who may do what. A role grants its own rights and nothing else."""

RIGHTS = {
    "viewer": {"read"},
    "clerk": {"read", "deposit"},
    "manager": {"read", "deposit", "withdraw", "close"},
}


def allowed(role, right):
    """Whether a role has a right. An unknown role has none."""
    return right in RIGHTS.get(role, set())

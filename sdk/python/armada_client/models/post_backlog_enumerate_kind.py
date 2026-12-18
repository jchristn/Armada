from ..enums import OpenStrEnum


class PostBacklogEnumerateKind(OpenStrEnum):
    BUG = "Bug"
    CHORE = "Chore"
    FEATURE = "Feature"
    INITIATIVE = "Initiative"
    REFACTOR = "Refactor"
    RESEARCH = "Research"

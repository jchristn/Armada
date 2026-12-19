from ..enums import OpenStrEnum


class StageOutputCheckKindEnum(OpenStrEnum):
    ARTIFACT_PRESENT = "ArtifactPresent"
    LENGTH_WITHIN = "LengthWithin"
    LINKS_RESOLVE = "LinksResolve"
    SCHEMA_VALID = "SchemaValid"

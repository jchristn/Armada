from ..enums import OpenStrEnum


class ReleaseAuditActKindEnum(OpenStrEnum):
    APPROVAL = "Approval"
    BUILD = "Build"
    DEPENDENT_UPDATES = "DependentUpdates"
    OTHER_STAGE = "OtherStage"
    OUTWARD_POST = "OutwardPost"
    PUBLISH = "Publish"
    REGISTRY_PUSH = "RegistryPush"
    SECRET_DELIVERY = "SecretDelivery"
    VERIFY = "Verify"

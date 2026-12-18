from ..enums import OpenStrEnum


class SecretKindEnum(OpenStrEnum):
    OTHER = "Other"
    PASSWORD = "Password"
    PEER_CREDENTIAL = "PeerCredential"
    SIGNING_KEY = "SigningKey"
    TOKEN = "Token"
    WEBHOOK_SECRET = "WebhookSecret"

from ..enums import OpenStrEnum


class SecretKindEnum(OpenStrEnum):
    FILE = "File"
    KEY_PAIR = "KeyPair"
    OTHER = "Other"
    PASSWORD = "Password"
    PEER_CREDENTIAL = "PeerCredential"
    REGISTRY_KEY = "RegistryKey"
    SIGNING_KEY = "SigningKey"
    TOKEN = "Token"
    WEBHOOK_SECRET = "WebhookSecret"

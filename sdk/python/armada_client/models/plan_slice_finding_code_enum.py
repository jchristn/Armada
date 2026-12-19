from ..enums import OpenStrEnum


class PlanSliceFindingCodeEnum(OpenStrEnum):
    CAPTAIN_OUT_OF_SCOPE = "CaptainOutOfScope"
    EMPLOYEE_LACKS_DUTY = "EmployeeLacksDuty"
    INVALID_CAPTAIN_TARGET = "InvalidCaptainTarget"
    INVALID_ESTIMATE = "InvalidEstimate"
    INVALID_TIER = "InvalidTier"
    NEEDS_CONTRACT_V5 = "NeedsContractV5"
    NO_CANDIDATE = "NoCandidate"
    TOO_LARGE = "TooLarge"
    UNKNOWN_DUTY = "UnknownDuty"
    UNKNOWN_EMPLOYEE = "UnknownEmployee"
    UNKNOWN_VERIFIER = "UnknownVerifier"
    VERIFIER_IS_BUILDER = "VerifierIsBuilder"

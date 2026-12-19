from ..enums import OpenStrEnum


class PropagationHoldReasonEnum(OpenStrEnum):
    CYCLE = "Cycle"
    PIPELINE_PUBLISHES = "PipelinePublishes"
    PROPAGATES_BACK = "PropagatesBack"

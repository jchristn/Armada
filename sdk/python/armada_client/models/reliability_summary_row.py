from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.reliability_summary_row_failure_kinds import ReliabilitySummaryRowFailureKinds
    from ..models.reliability_summary_row_runtime_failure_kinds import ReliabilitySummaryRowRuntimeFailureKinds
    from ..models.reliability_summary_row_tiers import ReliabilitySummaryRowTiers


T = TypeVar("T", bound="ReliabilitySummaryRow")

_WIRE_NAMES = camel_names(
    "Model",
    "EmployeeName",
    "Attempts",
    "Completed",
    "Failed",
    "Relaunched",
    "Repairs",
    "TierUps",
    "Unclassified",
    "CompletionRate",
    "UnclassifiedRate",
    "FailureKinds",
    "RuntimeFailureKinds",
    "Tiers",
    "MedianDurationMs",
)


@_attrs_define
class ReliabilitySummaryRow:
    """
    Attributes:
        model (str):
        employee_name (str):
        attempts (int):
        completed (int):
        failed (int):
        relaunched (int):
        repairs (int):
        tier_ups (int):
        unclassified (int):
        completion_rate (float):
        unclassified_rate (float):
        failure_kinds (ReliabilitySummaryRowFailureKinds):
        runtime_failure_kinds (ReliabilitySummaryRowRuntimeFailureKinds):
        tiers (ReliabilitySummaryRowTiers):
        median_duration_ms (int | None | Unset):
    """

    model: str
    employee_name: str
    attempts: int
    completed: int
    failed: int
    relaunched: int
    repairs: int
    tier_ups: int
    unclassified: int
    completion_rate: float
    unclassified_rate: float
    failure_kinds: ReliabilitySummaryRowFailureKinds
    runtime_failure_kinds: ReliabilitySummaryRowRuntimeFailureKinds
    tiers: ReliabilitySummaryRowTiers
    median_duration_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        model = self.model

        employee_name = self.employee_name

        attempts = self.attempts

        completed = self.completed

        failed = self.failed

        relaunched = self.relaunched

        repairs = self.repairs

        tier_ups = self.tier_ups

        unclassified = self.unclassified

        completion_rate = self.completion_rate

        unclassified_rate = self.unclassified_rate

        failure_kinds = self.failure_kinds.to_dict()

        runtime_failure_kinds = self.runtime_failure_kinds.to_dict()

        tiers = self.tiers.to_dict()

        median_duration_ms: int | None | Unset
        if isinstance(self.median_duration_ms, Unset):
            median_duration_ms = UNSET
        else:
            median_duration_ms = self.median_duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Model": model,
                "EmployeeName": employee_name,
                "Attempts": attempts,
                "Completed": completed,
                "Failed": failed,
                "Relaunched": relaunched,
                "Repairs": repairs,
                "TierUps": tier_ups,
                "Unclassified": unclassified,
                "CompletionRate": completion_rate,
                "UnclassifiedRate": unclassified_rate,
                "FailureKinds": failure_kinds,
                "RuntimeFailureKinds": runtime_failure_kinds,
                "Tiers": tiers,
            }
        )
        if median_duration_ms is not UNSET:
            field_dict["MedianDurationMs"] = median_duration_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.reliability_summary_row_failure_kinds import ReliabilitySummaryRowFailureKinds  # noqa: PLC0415
        from ..models.reliability_summary_row_runtime_failure_kinds import ReliabilitySummaryRowRuntimeFailureKinds  # noqa: PLC0415
        from ..models.reliability_summary_row_tiers import ReliabilitySummaryRowTiers  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        model = d.pop("Model")

        employee_name = d.pop("EmployeeName")

        attempts = d.pop("Attempts")

        completed = d.pop("Completed")

        failed = d.pop("Failed")

        relaunched = d.pop("Relaunched")

        repairs = d.pop("Repairs")

        tier_ups = d.pop("TierUps")

        unclassified = d.pop("Unclassified")

        completion_rate = d.pop("CompletionRate")

        unclassified_rate = d.pop("UnclassifiedRate")

        failure_kinds = ReliabilitySummaryRowFailureKinds.from_dict(d.pop("FailureKinds"))

        runtime_failure_kinds = ReliabilitySummaryRowRuntimeFailureKinds.from_dict(d.pop("RuntimeFailureKinds"))

        tiers = ReliabilitySummaryRowTiers.from_dict(d.pop("Tiers"))

        def _parse_median_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        median_duration_ms = _parse_median_duration_ms(d.pop("MedianDurationMs", UNSET))

        reliability_summary_row = cls(
            model=model,
            employee_name=employee_name,
            attempts=attempts,
            completed=completed,
            failed=failed,
            relaunched=relaunched,
            repairs=repairs,
            tier_ups=tier_ups,
            unclassified=unclassified,
            completion_rate=completion_rate,
            unclassified_rate=unclassified_rate,
            failure_kinds=failure_kinds,
            runtime_failure_kinds=runtime_failure_kinds,
            tiers=tiers,
            median_duration_ms=median_duration_ms,
        )

        reliability_summary_row.additional_properties = d
        return reliability_summary_row

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties

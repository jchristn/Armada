from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="VesselHealthEvaluationStart")

_WIRE_NAMES = camel_names(
    "JobId",
    "AlreadyRunning",
    "VesselCount",
)


@_attrs_define
class VesselHealthEvaluationStart:
    """
    Attributes:
        job_id (str):
        already_running (bool):
        vessel_count (int):
    """

    job_id: str
    already_running: bool
    vessel_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        job_id = self.job_id

        already_running = self.already_running

        vessel_count = self.vessel_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "JobId": job_id,
                "AlreadyRunning": already_running,
                "VesselCount": vessel_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        job_id = d.pop("JobId")

        already_running = d.pop("AlreadyRunning")

        vessel_count = d.pop("VesselCount")

        vessel_health_evaluation_start = cls(
            job_id=job_id,
            already_running=already_running,
            vessel_count=vessel_count,
        )

        vessel_health_evaluation_start.additional_properties = d
        return vessel_health_evaluation_start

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

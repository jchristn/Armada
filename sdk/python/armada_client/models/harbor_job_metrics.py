from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.harbor_job_bucket import HarborJobBucket


T = TypeVar("T", bound="HarborJobMetrics")

_WIRE_NAMES = camel_names(
    "Buckets",
    "MissionsFinished",
    "MissionsFailed",
    "InteractiveFinished",
    "InteractiveFailed",
    "Running",
)


@_attrs_define
class HarborJobMetrics:
    """
    Attributes:
        buckets (list[HarborJobBucket]):
        missions_finished (int):
        missions_failed (int):
        interactive_finished (int):
        interactive_failed (int):
        running (int):
    """

    buckets: list[HarborJobBucket]
    missions_finished: int
    missions_failed: int
    interactive_finished: int
    interactive_failed: int
    running: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        missions_finished = self.missions_finished

        missions_failed = self.missions_failed

        interactive_finished = self.interactive_finished

        interactive_failed = self.interactive_failed

        running = self.running

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Buckets": buckets,
                "MissionsFinished": missions_finished,
                "MissionsFailed": missions_failed,
                "InteractiveFinished": interactive_finished,
                "InteractiveFailed": interactive_failed,
                "Running": running,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_job_bucket import HarborJobBucket  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = HarborJobBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        missions_finished = d.pop("MissionsFinished")

        missions_failed = d.pop("MissionsFailed")

        interactive_finished = d.pop("InteractiveFinished")

        interactive_failed = d.pop("InteractiveFailed")

        running = d.pop("Running")

        harbor_job_metrics = cls(
            buckets=buckets,
            missions_finished=missions_finished,
            missions_failed=missions_failed,
            interactive_finished=interactive_finished,
            interactive_failed=interactive_failed,
            running=running,
        )

        harbor_job_metrics.additional_properties = d
        return harbor_job_metrics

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

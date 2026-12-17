from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HarborJobBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "MissionsFinished",
    "MissionsFailed",
    "InteractiveFinished",
    "InteractiveFailed",
)


@_attrs_define
class HarborJobBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        missions_finished (int):
        missions_failed (int):
        interactive_finished (int):
        interactive_failed (int):
    """

    bucket_start_utc: datetime.datetime
    missions_finished: int
    missions_failed: int
    interactive_finished: int
    interactive_failed: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        bucket_start_utc = utc_text(self.bucket_start_utc)

        missions_finished = self.missions_finished

        missions_failed = self.missions_failed

        interactive_finished = self.interactive_finished

        interactive_failed = self.interactive_failed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "MissionsFinished": missions_finished,
                "MissionsFailed": missions_failed,
                "InteractiveFinished": interactive_finished,
                "InteractiveFailed": interactive_failed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        missions_finished = d.pop("MissionsFinished")

        missions_failed = d.pop("MissionsFailed")

        interactive_finished = d.pop("InteractiveFinished")

        interactive_failed = d.pop("InteractiveFailed")

        harbor_job_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            missions_finished=missions_finished,
            missions_failed=missions_failed,
            interactive_finished=interactive_finished,
            interactive_failed=interactive_failed,
        )

        harbor_job_bucket.additional_properties = d
        return harbor_job_bucket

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

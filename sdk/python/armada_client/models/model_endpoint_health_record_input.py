from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelEndpointHealthRecordInput")

_WIRE_NAMES = camel_names(
    "TimestampUtc",
    "Success",
)


@_attrs_define
class ModelEndpointHealthRecordInput:
    """
    Attributes:
        timestamp_utc (datetime.datetime | Unset):
        success (bool | Unset):
    """

    timestamp_utc: datetime.datetime | Unset = UNSET
    success: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        timestamp_utc: str | Unset = UNSET
        if not isinstance(self.timestamp_utc, Unset):
            timestamp_utc = utc_text(self.timestamp_utc)

        success = self.success

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if timestamp_utc is not UNSET:
            field_dict["TimestampUtc"] = timestamp_utc
        if success is not UNSET:
            field_dict["Success"] = success

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _timestamp_utc = d.pop("TimestampUtc", UNSET)
        timestamp_utc: datetime.datetime | Unset
        if isinstance(_timestamp_utc, Unset):
            timestamp_utc = UNSET
        else:
            timestamp_utc = datetime.datetime.fromisoformat(_timestamp_utc)

        success = d.pop("Success", UNSET)

        model_endpoint_health_record_input = cls(
            timestamp_utc=timestamp_utc,
            success=success,
        )

        model_endpoint_health_record_input.additional_properties = d
        return model_endpoint_health_record_input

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

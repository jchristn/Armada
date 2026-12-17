from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxStoreHealth")

_WIRE_NAMES = camel_names(
    "Target",
    "Healthy",
    "LatencyMs",
    "CheckedUtc",
    "Message",
)


@_attrs_define
class BlackBoxStoreHealth:
    """
    Attributes:
        target (BlackBoxStorageTargetEnum):
        healthy (bool):
        latency_ms (int):
        checked_utc (datetime.datetime):
        message (None | str | Unset):
    """

    target: BlackBoxStorageTargetEnum
    healthy: bool
    latency_ms: int
    checked_utc: datetime.datetime
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        target = self.target.value

        healthy = self.healthy

        latency_ms = self.latency_ms

        checked_utc = utc_text(self.checked_utc)

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Target": target,
                "Healthy": healthy,
                "LatencyMs": latency_ms,
                "CheckedUtc": checked_utc,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        target = BlackBoxStorageTargetEnum(d.pop("Target"))

        healthy = d.pop("Healthy")

        latency_ms = d.pop("LatencyMs")

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        black_box_store_health = cls(
            target=target,
            healthy=healthy,
            latency_ms=latency_ms,
            checked_utc=checked_utc,
            message=message,
        )

        black_box_store_health.additional_properties = d
        return black_box_store_health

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

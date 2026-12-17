from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.harbor_capability import HarborCapability


T = TypeVar("T", bound="AdmiralRuntimeInventory")

_WIRE_NAMES = camel_names(
    "Runtimes",
    "CheckedUtc",
)


@_attrs_define
class AdmiralRuntimeInventory:
    """
    Attributes:
        runtimes (list[HarborCapability]):
        checked_utc (datetime.datetime):
    """

    runtimes: list[HarborCapability]
    checked_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtimes = []
        for runtimes_item_data in self.runtimes:
            runtimes_item = runtimes_item_data.to_dict()
            runtimes.append(runtimes_item)

        checked_utc = utc_text(self.checked_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtimes": runtimes,
                "CheckedUtc": checked_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_capability import HarborCapability  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtimes = []
        _runtimes = d.pop("Runtimes")
        for runtimes_item_data in _runtimes:
            runtimes_item = HarborCapability.from_dict(runtimes_item_data)

            runtimes.append(runtimes_item)

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        admiral_runtime_inventory = cls(
            runtimes=runtimes,
            checked_utc=checked_utc,
        )

        admiral_runtime_inventory.additional_properties = d
        return admiral_runtime_inventory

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

from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FreezeHold")

_WIRE_NAMES = camel_names(
    "FreezeId",
    "CancelsRunningWork",
    "Reason",
)


@_attrs_define
class FreezeHold:
    """
    Attributes:
        freeze_id (str):
        cancels_running_work (bool):
        reason (None | str | Unset):
    """

    freeze_id: str
    cancels_running_work: bool
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        freeze_id = self.freeze_id

        cancels_running_work = self.cancels_running_work

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FreezeId": freeze_id,
                "CancelsRunningWork": cancels_running_work,
            }
        )
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        freeze_id = d.pop("FreezeId")

        cancels_running_work = d.pop("CancelsRunningWork")

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        freeze_hold = cls(
            freeze_id=freeze_id,
            cancels_running_work=cancels_running_work,
            reason=reason,
        )

        freeze_hold.additional_properties = d
        return freeze_hold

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

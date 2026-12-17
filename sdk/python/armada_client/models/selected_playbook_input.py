from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.playbook_delivery_mode_enum import PlaybookDeliveryModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SelectedPlaybookInput")

_WIRE_NAMES = camel_names(
    "PlaybookId",
    "DeliveryMode",
)


@_attrs_define
class SelectedPlaybookInput:
    """
    Attributes:
        playbook_id (str | Unset):
        delivery_mode (PlaybookDeliveryModeEnum | Unset):
    """

    playbook_id: str | Unset = UNSET
    delivery_mode: PlaybookDeliveryModeEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        playbook_id = self.playbook_id

        delivery_mode: str | Unset = UNSET
        if not isinstance(self.delivery_mode, Unset):
            delivery_mode = self.delivery_mode.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if playbook_id is not UNSET:
            field_dict["PlaybookId"] = playbook_id
        if delivery_mode is not UNSET:
            field_dict["DeliveryMode"] = delivery_mode

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        playbook_id = d.pop("PlaybookId", UNSET)

        _delivery_mode = d.pop("DeliveryMode", UNSET)
        delivery_mode: PlaybookDeliveryModeEnum | Unset
        if isinstance(_delivery_mode, Unset):
            delivery_mode = UNSET
        else:
            delivery_mode = PlaybookDeliveryModeEnum(_delivery_mode)

        selected_playbook_input = cls(
            playbook_id=playbook_id,
            delivery_mode=delivery_mode,
        )

        selected_playbook_input.additional_properties = d
        return selected_playbook_input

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

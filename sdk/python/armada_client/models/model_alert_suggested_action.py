from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_alert_action_enum import ModelAlertActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelAlertSuggestedAction")

_WIRE_NAMES = camel_names(
    "Action",
    "Label",
    "Description",
    "Available",
    "Recommended",
    "UnavailableReason",
)


@_attrs_define
class ModelAlertSuggestedAction:
    """
    Attributes:
        action (ModelAlertActionEnum):
        label (str):
        description (str):
        available (bool):
        recommended (bool):
        unavailable_reason (None | str | Unset):
    """

    action: ModelAlertActionEnum
    label: str
    description: str
    available: bool
    recommended: bool
    unavailable_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        action = self.action.value

        label = self.label

        description = self.description

        available = self.available

        recommended = self.recommended

        unavailable_reason: None | str | Unset
        if isinstance(self.unavailable_reason, Unset):
            unavailable_reason = UNSET
        else:
            unavailable_reason = self.unavailable_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Action": action,
                "Label": label,
                "Description": description,
                "Available": available,
                "Recommended": recommended,
            }
        )
        if unavailable_reason is not UNSET:
            field_dict["UnavailableReason"] = unavailable_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        action = ModelAlertActionEnum(d.pop("Action"))

        label = d.pop("Label")

        description = d.pop("Description")

        available = d.pop("Available")

        recommended = d.pop("Recommended")

        def _parse_unavailable_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unavailable_reason = _parse_unavailable_reason(d.pop("UnavailableReason", UNSET))

        model_alert_suggested_action = cls(
            action=action,
            label=label,
            description=description,
            available=available,
            recommended=recommended,
            unavailable_reason=unavailable_reason,
        )

        model_alert_suggested_action.additional_properties = d
        return model_alert_suggested_action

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

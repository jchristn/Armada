from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_alert_action_enum import ModelAlertActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelAlertApplyRequest")

_WIRE_NAMES = camel_names(
    "Action",
    "Days",
)


@_attrs_define
class ModelAlertApplyRequest:
    """
    Attributes:
        action (ModelAlertActionEnum | None | Unset):
        days (int | None | Unset):
    """

    action: ModelAlertActionEnum | None | Unset = UNSET
    days: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, ModelAlertActionEnum):
            action = self.action.value
        else:
            action = self.action

        days: int | None | Unset
        if isinstance(self.days, Unset):
            days = UNSET
        else:
            days = self.days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if action is not UNSET:
            field_dict["Action"] = action
        if days is not UNSET:
            field_dict["Days"] = days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_action(data: object) -> ModelAlertActionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                action_type_0 = ModelAlertActionEnum(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelAlertActionEnum | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        days = _parse_days(d.pop("Days", UNSET))

        model_alert_apply_request = cls(
            action=action,
            days=days,
        )

        model_alert_apply_request.additional_properties = d
        return model_alert_apply_request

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

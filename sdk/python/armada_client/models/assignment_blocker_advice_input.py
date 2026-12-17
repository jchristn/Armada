from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.assignment_blocker_action_enum import AssignmentBlockerActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AssignmentBlockerAdviceInput")

_WIRE_NAMES = camel_names(
    "Text",
    "Action",
    "TargetType",
    "TargetId",
    "Setting",
    "CurrentValue",
    "SuggestedValue",
)


@_attrs_define
class AssignmentBlockerAdviceInput:
    """
    Attributes:
        text (str | Unset):
        action (AssignmentBlockerActionEnum | None | Unset):
        target_type (None | str | Unset):
        target_id (None | str | Unset):
        setting (None | str | Unset):
        current_value (int | None | Unset):
        suggested_value (int | None | Unset):
    """

    text: str | Unset = UNSET
    action: AssignmentBlockerActionEnum | None | Unset = UNSET
    target_type: None | str | Unset = UNSET
    target_id: None | str | Unset = UNSET
    setting: None | str | Unset = UNSET
    current_value: int | None | Unset = UNSET
    suggested_value: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        text = self.text

        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, AssignmentBlockerActionEnum):
            action = self.action.value
        else:
            action = self.action

        target_type: None | str | Unset
        if isinstance(self.target_type, Unset):
            target_type = UNSET
        else:
            target_type = self.target_type

        target_id: None | str | Unset
        if isinstance(self.target_id, Unset):
            target_id = UNSET
        else:
            target_id = self.target_id

        setting: None | str | Unset
        if isinstance(self.setting, Unset):
            setting = UNSET
        else:
            setting = self.setting

        current_value: int | None | Unset
        if isinstance(self.current_value, Unset):
            current_value = UNSET
        else:
            current_value = self.current_value

        suggested_value: int | None | Unset
        if isinstance(self.suggested_value, Unset):
            suggested_value = UNSET
        else:
            suggested_value = self.suggested_value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if text is not UNSET:
            field_dict["Text"] = text
        if action is not UNSET:
            field_dict["Action"] = action
        if target_type is not UNSET:
            field_dict["TargetType"] = target_type
        if target_id is not UNSET:
            field_dict["TargetId"] = target_id
        if setting is not UNSET:
            field_dict["Setting"] = setting
        if current_value is not UNSET:
            field_dict["CurrentValue"] = current_value
        if suggested_value is not UNSET:
            field_dict["SuggestedValue"] = suggested_value

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        text = d.pop("Text", UNSET)

        def _parse_action(data: object) -> AssignmentBlockerActionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                action_type_0 = AssignmentBlockerActionEnum(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AssignmentBlockerActionEnum | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_target_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_type = _parse_target_type(d.pop("TargetType", UNSET))

        def _parse_target_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_id = _parse_target_id(d.pop("TargetId", UNSET))

        def _parse_setting(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        setting = _parse_setting(d.pop("Setting", UNSET))

        def _parse_current_value(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        current_value = _parse_current_value(d.pop("CurrentValue", UNSET))

        def _parse_suggested_value(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        suggested_value = _parse_suggested_value(d.pop("SuggestedValue", UNSET))

        assignment_blocker_advice_input = cls(
            text=text,
            action=action,
            target_type=target_type,
            target_id=target_id,
            setting=setting,
            current_value=current_value,
            suggested_value=suggested_value,
        )

        assignment_blocker_advice_input.additional_properties = d
        return assignment_blocker_advice_input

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

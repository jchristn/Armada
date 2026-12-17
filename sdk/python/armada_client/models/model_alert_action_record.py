from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_alert_action_enum import ModelAlertActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelAlertActionRecord")

_WIRE_NAMES = camel_names(
    "Action",
    "AppliedUtc",
    "Changed",
    "Result",
    "UserId",
    "TargetId",
)


@_attrs_define
class ModelAlertActionRecord:
    """
    Attributes:
        action (ModelAlertActionEnum):
        applied_utc (datetime.datetime):
        changed (bool):
        result (str):
        user_id (None | str | Unset):
        target_id (None | str | Unset):
    """

    action: ModelAlertActionEnum
    applied_utc: datetime.datetime
    changed: bool
    result: str
    user_id: None | str | Unset = UNSET
    target_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        action = self.action.value

        applied_utc = utc_text(self.applied_utc)

        changed = self.changed

        result = self.result

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        target_id: None | str | Unset
        if isinstance(self.target_id, Unset):
            target_id = UNSET
        else:
            target_id = self.target_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Action": action,
                "AppliedUtc": applied_utc,
                "Changed": changed,
                "Result": result,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if target_id is not UNSET:
            field_dict["TargetId"] = target_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        action = ModelAlertActionEnum(d.pop("Action"))

        applied_utc = datetime.datetime.fromisoformat(d.pop("AppliedUtc"))

        changed = d.pop("Changed")

        result = d.pop("Result")

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_target_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_id = _parse_target_id(d.pop("TargetId", UNSET))

        model_alert_action_record = cls(
            action=action,
            applied_utc=applied_utc,
            changed=changed,
            result=result,
            user_id=user_id,
            target_id=target_id,
        )

        model_alert_action_record.additional_properties = d
        return model_alert_action_record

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

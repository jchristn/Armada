from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.freeze_release_action_enum import FreezeReleaseActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FreezeReleaseRequest")

_WIRE_NAMES = camel_names(
    "Reason",
    "Action",
    "Limit",
)


@_attrs_define
class FreezeReleaseRequest:
    """
    Attributes:
        reason (None | str | Unset):
        action (FreezeReleaseActionEnum | Unset):
        limit (int | None | Unset):
    """

    reason: None | str | Unset = UNSET
    action: FreezeReleaseActionEnum | Unset = UNSET
    limit: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        action: str | Unset = UNSET
        if not isinstance(self.action, Unset):
            action = self.action.value

        limit: int | None | Unset
        if isinstance(self.limit, Unset):
            limit = UNSET
        else:
            limit = self.limit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if action is not UNSET:
            field_dict["Action"] = action
        if limit is not UNSET:
            field_dict["Limit"] = limit

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        _action = d.pop("Action", UNSET)
        action: FreezeReleaseActionEnum | Unset
        if isinstance(_action, Unset):
            action = UNSET
        else:
            action = FreezeReleaseActionEnum(_action)

        def _parse_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        limit = _parse_limit(d.pop("Limit", UNSET))

        freeze_release_request = cls(
            reason=reason,
            action=action,
            limit=limit,
        )

        freeze_release_request.additional_properties = d
        return freeze_release_request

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

from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageSelectionRecoveryRequest")

_WIRE_NAMES = camel_names(
    "ExpectedRevision",
    "AllowFallback",
    "ReserveException",
    "Reason",
)


@_attrs_define
class UsageSelectionRecoveryRequest:
    """
    Attributes:
        expected_revision (int | Unset):
        allow_fallback (bool | Unset):
        reserve_exception (bool | Unset):
        reason (str | Unset):
    """

    expected_revision: int | Unset = UNSET
    allow_fallback: bool | Unset = UNSET
    reserve_exception: bool | Unset = UNSET
    reason: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        expected_revision = self.expected_revision

        allow_fallback = self.allow_fallback

        reserve_exception = self.reserve_exception

        reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if expected_revision is not UNSET:
            field_dict["ExpectedRevision"] = expected_revision
        if allow_fallback is not UNSET:
            field_dict["AllowFallback"] = allow_fallback
        if reserve_exception is not UNSET:
            field_dict["ReserveException"] = reserve_exception
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        expected_revision = d.pop("ExpectedRevision", UNSET)

        allow_fallback = d.pop("AllowFallback", UNSET)

        reserve_exception = d.pop("ReserveException", UNSET)

        reason = d.pop("Reason", UNSET)

        usage_selection_recovery_request = cls(
            expected_revision=expected_revision,
            allow_fallback=allow_fallback,
            reserve_exception=reserve_exception,
            reason=reason,
        )

        usage_selection_recovery_request.additional_properties = d
        return usage_selection_recovery_request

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

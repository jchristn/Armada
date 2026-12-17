from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RunApprovalOptionsInput")

_WIRE_NAMES = camel_names(
    "ApproveAll",
    "TimeoutSeconds",
    "TimeoutDecision",
)


@_attrs_define
class RunApprovalOptionsInput:
    """
    Attributes:
        approve_all (bool | Unset):
        timeout_seconds (int | Unset):
        timeout_decision (ApprovalTimeoutDecisionEnum | Unset):
    """

    approve_all: bool | Unset = UNSET
    timeout_seconds: int | Unset = UNSET
    timeout_decision: ApprovalTimeoutDecisionEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        approve_all = self.approve_all

        timeout_seconds = self.timeout_seconds

        timeout_decision: str | Unset = UNSET
        if not isinstance(self.timeout_decision, Unset):
            timeout_decision = self.timeout_decision.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if approve_all is not UNSET:
            field_dict["ApproveAll"] = approve_all
        if timeout_seconds is not UNSET:
            field_dict["TimeoutSeconds"] = timeout_seconds
        if timeout_decision is not UNSET:
            field_dict["TimeoutDecision"] = timeout_decision

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        approve_all = d.pop("ApproveAll", UNSET)

        timeout_seconds = d.pop("TimeoutSeconds", UNSET)

        _timeout_decision = d.pop("TimeoutDecision", UNSET)
        timeout_decision: ApprovalTimeoutDecisionEnum | Unset
        if isinstance(_timeout_decision, Unset):
            timeout_decision = UNSET
        else:
            timeout_decision = ApprovalTimeoutDecisionEnum(_timeout_decision)

        run_approval_options_input = cls(
            approve_all=approve_all,
            timeout_seconds=timeout_seconds,
            timeout_decision=timeout_decision,
        )

        run_approval_options_input.additional_properties = d
        return run_approval_options_input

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

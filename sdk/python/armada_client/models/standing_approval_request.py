from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.host_command_act_kind_enum import HostCommandActKindEnum
from ..models.standing_approval_scope_enum import StandingApprovalScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StandingApprovalRequest")

_WIRE_NAMES = camel_names(
    "Scope",
    "EmployeeId",
    "Acts",
    "Reason",
)


@_attrs_define
class StandingApprovalRequest:
    """
    Attributes:
        scope (StandingApprovalScopeEnum | Unset):
        employee_id (None | str | Unset):
        acts (list[HostCommandActKindEnum] | Unset):
        reason (None | str | Unset):
    """

    scope: StandingApprovalScopeEnum | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    acts: list[HostCommandActKindEnum] | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        acts: list[str] | Unset = UNSET
        if not isinstance(self.acts, Unset):
            acts = []
            for acts_item_data in self.acts:
                acts_item = acts_item_data.value
                acts.append(acts_item)

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if acts is not UNSET:
            field_dict["Acts"] = acts
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _scope = d.pop("Scope", UNSET)
        scope: StandingApprovalScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = StandingApprovalScopeEnum(_scope)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        _acts = d.pop("Acts", UNSET)
        acts: list[HostCommandActKindEnum] | Unset = UNSET
        if _acts is not UNSET:
            acts = []
            for acts_item_data in _acts:
                acts_item = HostCommandActKindEnum(acts_item_data)

                acts.append(acts_item)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        standing_approval_request = cls(
            scope=scope,
            employee_id=employee_id,
            acts=acts,
            reason=reason,
        )

        standing_approval_request.additional_properties = d
        return standing_approval_request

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

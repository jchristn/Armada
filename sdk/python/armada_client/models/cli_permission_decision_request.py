from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_decision_enum import CliPermissionDecisionEnum
from ..models.cli_permission_rule_scope_enum import CliPermissionRuleScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CliPermissionDecisionRequest")

_WIRE_NAMES = camel_names(
    "Decision",
    "Message",
    "RulePattern",
    "RuleScope",
)


@_attrs_define
class CliPermissionDecisionRequest:
    """
    Attributes:
        decision (CliPermissionDecisionEnum | Unset):
        message (None | str | Unset):
        rule_pattern (None | str | Unset):
        rule_scope (CliPermissionRuleScopeEnum | Unset):
    """

    decision: CliPermissionDecisionEnum | Unset = UNSET
    message: None | str | Unset = UNSET
    rule_pattern: None | str | Unset = UNSET
    rule_scope: CliPermissionRuleScopeEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        decision: str | Unset = UNSET
        if not isinstance(self.decision, Unset):
            decision = self.decision.value

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        rule_pattern: None | str | Unset
        if isinstance(self.rule_pattern, Unset):
            rule_pattern = UNSET
        else:
            rule_pattern = self.rule_pattern

        rule_scope: str | Unset = UNSET
        if not isinstance(self.rule_scope, Unset):
            rule_scope = self.rule_scope.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if decision is not UNSET:
            field_dict["Decision"] = decision
        if message is not UNSET:
            field_dict["Message"] = message
        if rule_pattern is not UNSET:
            field_dict["RulePattern"] = rule_pattern
        if rule_scope is not UNSET:
            field_dict["RuleScope"] = rule_scope

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _decision = d.pop("Decision", UNSET)
        decision: CliPermissionDecisionEnum | Unset
        if isinstance(_decision, Unset):
            decision = UNSET
        else:
            decision = CliPermissionDecisionEnum(_decision)

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_rule_pattern(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_pattern = _parse_rule_pattern(d.pop("RulePattern", UNSET))

        _rule_scope = d.pop("RuleScope", UNSET)
        rule_scope: CliPermissionRuleScopeEnum | Unset
        if isinstance(_rule_scope, Unset):
            rule_scope = UNSET
        else:
            rule_scope = CliPermissionRuleScopeEnum(_rule_scope)

        cli_permission_decision_request = cls(
            decision=decision,
            message=message,
            rule_pattern=rule_pattern,
            rule_scope=rule_scope,
        )

        cli_permission_decision_request.additional_properties = d
        return cli_permission_decision_request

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

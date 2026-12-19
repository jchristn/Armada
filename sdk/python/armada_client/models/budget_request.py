from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.budget_action_enum import BudgetActionEnum
from ..models.budget_measure_enum import BudgetMeasureEnum
from ..models.budget_period_enum import BudgetPeriodEnum
from ..models.budget_scope_enum import BudgetScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BudgetRequest")

_WIRE_NAMES = camel_names(
    "Scope",
    "ScopeId",
    "Measure",
    "LoginId",
    "Period",
    "Limit",
    "Action",
    "Reason",
)


@_attrs_define
class BudgetRequest:
    """
    Attributes:
        scope (BudgetScopeEnum | None | Unset):
        scope_id (None | str | Unset):
        measure (BudgetMeasureEnum | None | Unset):
        login_id (None | str | Unset):
        period (BudgetPeriodEnum | None | Unset):
        limit (float | None | Unset):
        action (BudgetActionEnum | None | Unset):
        reason (None | str | Unset):
    """

    scope: BudgetScopeEnum | None | Unset = UNSET
    scope_id: None | str | Unset = UNSET
    measure: BudgetMeasureEnum | None | Unset = UNSET
    login_id: None | str | Unset = UNSET
    period: BudgetPeriodEnum | None | Unset = UNSET
    limit: float | None | Unset = UNSET
    action: BudgetActionEnum | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        elif isinstance(self.scope, BudgetScopeEnum):
            scope = self.scope.value
        else:
            scope = self.scope

        scope_id: None | str | Unset
        if isinstance(self.scope_id, Unset):
            scope_id = UNSET
        else:
            scope_id = self.scope_id

        measure: None | str | Unset
        if isinstance(self.measure, Unset):
            measure = UNSET
        elif isinstance(self.measure, BudgetMeasureEnum):
            measure = self.measure.value
        else:
            measure = self.measure

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        period: None | str | Unset
        if isinstance(self.period, Unset):
            period = UNSET
        elif isinstance(self.period, BudgetPeriodEnum):
            period = self.period.value
        else:
            period = self.period

        limit: float | None | Unset
        if isinstance(self.limit, Unset):
            limit = UNSET
        else:
            limit = self.limit

        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, BudgetActionEnum):
            action = self.action.value
        else:
            action = self.action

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
        if scope_id is not UNSET:
            field_dict["ScopeId"] = scope_id
        if measure is not UNSET:
            field_dict["Measure"] = measure
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if period is not UNSET:
            field_dict["Period"] = period
        if limit is not UNSET:
            field_dict["Limit"] = limit
        if action is not UNSET:
            field_dict["Action"] = action
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_scope(data: object) -> BudgetScopeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                scope_type_0 = BudgetScopeEnum(data)

                return scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BudgetScopeEnum | None | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_scope_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope_id = _parse_scope_id(d.pop("ScopeId", UNSET))

        def _parse_measure(data: object) -> BudgetMeasureEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                measure_type_0 = BudgetMeasureEnum(data)

                return measure_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BudgetMeasureEnum | None | Unset, data)

        measure = _parse_measure(d.pop("Measure", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_period(data: object) -> BudgetPeriodEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                period_type_0 = BudgetPeriodEnum(data)

                return period_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BudgetPeriodEnum | None | Unset, data)

        period = _parse_period(d.pop("Period", UNSET))

        def _parse_limit(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        limit = _parse_limit(d.pop("Limit", UNSET))

        def _parse_action(data: object) -> BudgetActionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                action_type_0 = BudgetActionEnum(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BudgetActionEnum | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        budget_request = cls(
            scope=scope,
            scope_id=scope_id,
            measure=measure,
            login_id=login_id,
            period=period,
            limit=limit,
            action=action,
            reason=reason,
        )

        budget_request.additional_properties = d
        return budget_request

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

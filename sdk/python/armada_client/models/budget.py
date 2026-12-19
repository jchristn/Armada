from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.budget_action_enum import BudgetActionEnum
from ..models.budget_measure_enum import BudgetMeasureEnum
from ..models.budget_period_enum import BudgetPeriodEnum
from ..models.budget_scope_enum import BudgetScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.budget_status import BudgetStatus


T = TypeVar("T", bound="Budget")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Scope",
    "Measure",
    "Period",
    "Limit",
    "Action",
    "CreatedUtc",
    "LastUpdateUtc",
    "ScopeId",
    "LoginId",
    "Reason",
    "SetByUserId",
    "WarnedUtc",
    "Status",
)


@_attrs_define
class Budget:
    """
    Attributes:
        id (str):
        tenant_id (str):
        scope (BudgetScopeEnum):
        measure (BudgetMeasureEnum):
        period (BudgetPeriodEnum):
        limit (float):
        action (BudgetActionEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        scope_id (None | str | Unset):
        login_id (None | str | Unset):
        reason (None | str | Unset):
        set_by_user_id (None | str | Unset):
        warned_utc (datetime.datetime | None | Unset):
        status (BudgetStatus | None | Unset):
    """

    id: str
    tenant_id: str
    scope: BudgetScopeEnum
    measure: BudgetMeasureEnum
    period: BudgetPeriodEnum
    limit: float
    action: BudgetActionEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    scope_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    set_by_user_id: None | str | Unset = UNSET
    warned_utc: datetime.datetime | None | Unset = UNSET
    status: BudgetStatus | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.budget_status import BudgetStatus  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        scope = self.scope.value

        measure = self.measure.value

        period = self.period.value

        limit = self.limit

        action = self.action.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        scope_id: None | str | Unset
        if isinstance(self.scope_id, Unset):
            scope_id = UNSET
        else:
            scope_id = self.scope_id

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        set_by_user_id: None | str | Unset
        if isinstance(self.set_by_user_id, Unset):
            set_by_user_id = UNSET
        else:
            set_by_user_id = self.set_by_user_id

        warned_utc: None | str | Unset
        if isinstance(self.warned_utc, Unset):
            warned_utc = UNSET
        elif isinstance(self.warned_utc, datetime.datetime):
            warned_utc = utc_text(self.warned_utc)
        else:
            warned_utc = self.warned_utc

        status: dict[str, Any] | None | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, BudgetStatus):
            status = self.status.to_dict()
        else:
            status = self.status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Scope": scope,
                "Measure": measure,
                "Period": period,
                "Limit": limit,
                "Action": action,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if scope_id is not UNSET:
            field_dict["ScopeId"] = scope_id
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if set_by_user_id is not UNSET:
            field_dict["SetByUserId"] = set_by_user_id
        if warned_utc is not UNSET:
            field_dict["WarnedUtc"] = warned_utc
        if status is not UNSET:
            field_dict["Status"] = status

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.budget_status import BudgetStatus  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        scope = BudgetScopeEnum(d.pop("Scope"))

        measure = BudgetMeasureEnum(d.pop("Measure"))

        period = BudgetPeriodEnum(d.pop("Period"))

        limit = d.pop("Limit")

        action = BudgetActionEnum(d.pop("Action"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_scope_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope_id = _parse_scope_id(d.pop("ScopeId", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_set_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        set_by_user_id = _parse_set_by_user_id(d.pop("SetByUserId", UNSET))

        def _parse_warned_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                warned_utc_type_0 = datetime.datetime.fromisoformat(data)

                return warned_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        warned_utc = _parse_warned_utc(d.pop("WarnedUtc", UNSET))

        def _parse_status(data: object) -> BudgetStatus | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                status_type_0 = BudgetStatus.from_dict(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BudgetStatus | None | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        budget = cls(
            id=id,
            tenant_id=tenant_id,
            scope=scope,
            measure=measure,
            period=period,
            limit=limit,
            action=action,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            scope_id=scope_id,
            login_id=login_id,
            reason=reason,
            set_by_user_id=set_by_user_id,
            warned_utc=warned_utc,
            status=status,
        )

        budget.additional_properties = d
        return budget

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

from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.freeze_placer_enum import FreezePlacerEnum
from ..models.freeze_scope_enum import FreezeScopeEnum
from ..models.freeze_state_enum import FreezeStateEnum
from ..models.guard_enum import GuardEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Freeze")

_WIRE_NAMES = camel_names(
    "Id",
    "Scope",
    "Reason",
    "Cancel",
    "PlacedBy",
    "CreatedUtc",
    "State",
    "TenantId",
    "ScopeId",
    "PlacedByUserId",
    "PlacedByEmployeeId",
    "Guard",
    "BudgetId",
    "PlacedFrom",
    "ReleasedUtc",
    "ReleasedByUserId",
    "ReleasedFrom",
    "ReleaseReason",
    "SubjectTitle",
    "HeldCount",
    "RunningCount",
    "MayRelease",
)


@_attrs_define
class Freeze:
    """
    Attributes:
        id (str):
        scope (FreezeScopeEnum):
        reason (str):
        cancel (bool):
        placed_by (FreezePlacerEnum):
        created_utc (datetime.datetime):
        state (FreezeStateEnum):
        tenant_id (None | str | Unset):
        scope_id (None | str | Unset):
        placed_by_user_id (None | str | Unset):
        placed_by_employee_id (None | str | Unset):
        guard (GuardEnum | None | Unset):
        budget_id (None | str | Unset):
        placed_from (None | str | Unset):
        released_utc (datetime.datetime | None | Unset):
        released_by_user_id (None | str | Unset):
        released_from (None | str | Unset):
        release_reason (None | str | Unset):
        subject_title (None | str | Unset):
        held_count (int | None | Unset):
        running_count (int | None | Unset):
        may_release (bool | None | Unset):
    """

    id: str
    scope: FreezeScopeEnum
    reason: str
    cancel: bool
    placed_by: FreezePlacerEnum
    created_utc: datetime.datetime
    state: FreezeStateEnum
    tenant_id: None | str | Unset = UNSET
    scope_id: None | str | Unset = UNSET
    placed_by_user_id: None | str | Unset = UNSET
    placed_by_employee_id: None | str | Unset = UNSET
    guard: GuardEnum | None | Unset = UNSET
    budget_id: None | str | Unset = UNSET
    placed_from: None | str | Unset = UNSET
    released_utc: datetime.datetime | None | Unset = UNSET
    released_by_user_id: None | str | Unset = UNSET
    released_from: None | str | Unset = UNSET
    release_reason: None | str | Unset = UNSET
    subject_title: None | str | Unset = UNSET
    held_count: int | None | Unset = UNSET
    running_count: int | None | Unset = UNSET
    may_release: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        scope = self.scope.value

        reason = self.reason

        cancel = self.cancel

        placed_by = self.placed_by.value

        created_utc = utc_text(self.created_utc)

        state = self.state.value

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        scope_id: None | str | Unset
        if isinstance(self.scope_id, Unset):
            scope_id = UNSET
        else:
            scope_id = self.scope_id

        placed_by_user_id: None | str | Unset
        if isinstance(self.placed_by_user_id, Unset):
            placed_by_user_id = UNSET
        else:
            placed_by_user_id = self.placed_by_user_id

        placed_by_employee_id: None | str | Unset
        if isinstance(self.placed_by_employee_id, Unset):
            placed_by_employee_id = UNSET
        else:
            placed_by_employee_id = self.placed_by_employee_id

        guard: None | str | Unset
        if isinstance(self.guard, Unset):
            guard = UNSET
        elif isinstance(self.guard, GuardEnum):
            guard = self.guard.value
        else:
            guard = self.guard

        budget_id: None | str | Unset
        if isinstance(self.budget_id, Unset):
            budget_id = UNSET
        else:
            budget_id = self.budget_id

        placed_from: None | str | Unset
        if isinstance(self.placed_from, Unset):
            placed_from = UNSET
        else:
            placed_from = self.placed_from

        released_utc: None | str | Unset
        if isinstance(self.released_utc, Unset):
            released_utc = UNSET
        elif isinstance(self.released_utc, datetime.datetime):
            released_utc = utc_text(self.released_utc)
        else:
            released_utc = self.released_utc

        released_by_user_id: None | str | Unset
        if isinstance(self.released_by_user_id, Unset):
            released_by_user_id = UNSET
        else:
            released_by_user_id = self.released_by_user_id

        released_from: None | str | Unset
        if isinstance(self.released_from, Unset):
            released_from = UNSET
        else:
            released_from = self.released_from

        release_reason: None | str | Unset
        if isinstance(self.release_reason, Unset):
            release_reason = UNSET
        else:
            release_reason = self.release_reason

        subject_title: None | str | Unset
        if isinstance(self.subject_title, Unset):
            subject_title = UNSET
        else:
            subject_title = self.subject_title

        held_count: int | None | Unset
        if isinstance(self.held_count, Unset):
            held_count = UNSET
        else:
            held_count = self.held_count

        running_count: int | None | Unset
        if isinstance(self.running_count, Unset):
            running_count = UNSET
        else:
            running_count = self.running_count

        may_release: bool | None | Unset
        if isinstance(self.may_release, Unset):
            may_release = UNSET
        else:
            may_release = self.may_release

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Scope": scope,
                "Reason": reason,
                "Cancel": cancel,
                "PlacedBy": placed_by,
                "CreatedUtc": created_utc,
                "State": state,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if scope_id is not UNSET:
            field_dict["ScopeId"] = scope_id
        if placed_by_user_id is not UNSET:
            field_dict["PlacedByUserId"] = placed_by_user_id
        if placed_by_employee_id is not UNSET:
            field_dict["PlacedByEmployeeId"] = placed_by_employee_id
        if guard is not UNSET:
            field_dict["Guard"] = guard
        if budget_id is not UNSET:
            field_dict["BudgetId"] = budget_id
        if placed_from is not UNSET:
            field_dict["PlacedFrom"] = placed_from
        if released_utc is not UNSET:
            field_dict["ReleasedUtc"] = released_utc
        if released_by_user_id is not UNSET:
            field_dict["ReleasedByUserId"] = released_by_user_id
        if released_from is not UNSET:
            field_dict["ReleasedFrom"] = released_from
        if release_reason is not UNSET:
            field_dict["ReleaseReason"] = release_reason
        if subject_title is not UNSET:
            field_dict["SubjectTitle"] = subject_title
        if held_count is not UNSET:
            field_dict["HeldCount"] = held_count
        if running_count is not UNSET:
            field_dict["RunningCount"] = running_count
        if may_release is not UNSET:
            field_dict["MayRelease"] = may_release

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        scope = FreezeScopeEnum(d.pop("Scope"))

        reason = d.pop("Reason")

        cancel = d.pop("Cancel")

        placed_by = FreezePlacerEnum(d.pop("PlacedBy"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        state = FreezeStateEnum(d.pop("State"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_scope_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope_id = _parse_scope_id(d.pop("ScopeId", UNSET))

        def _parse_placed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        placed_by_user_id = _parse_placed_by_user_id(d.pop("PlacedByUserId", UNSET))

        def _parse_placed_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        placed_by_employee_id = _parse_placed_by_employee_id(d.pop("PlacedByEmployeeId", UNSET))

        def _parse_guard(data: object) -> GuardEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                guard_type_0 = GuardEnum(data)

                return guard_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(GuardEnum | None | Unset, data)

        guard = _parse_guard(d.pop("Guard", UNSET))

        def _parse_budget_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        budget_id = _parse_budget_id(d.pop("BudgetId", UNSET))

        def _parse_placed_from(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        placed_from = _parse_placed_from(d.pop("PlacedFrom", UNSET))

        def _parse_released_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                released_utc_type_0 = datetime.datetime.fromisoformat(data)

                return released_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        released_utc = _parse_released_utc(d.pop("ReleasedUtc", UNSET))

        def _parse_released_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        released_by_user_id = _parse_released_by_user_id(d.pop("ReleasedByUserId", UNSET))

        def _parse_released_from(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        released_from = _parse_released_from(d.pop("ReleasedFrom", UNSET))

        def _parse_release_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_reason = _parse_release_reason(d.pop("ReleaseReason", UNSET))

        def _parse_subject_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_title = _parse_subject_title(d.pop("SubjectTitle", UNSET))

        def _parse_held_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        held_count = _parse_held_count(d.pop("HeldCount", UNSET))

        def _parse_running_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        running_count = _parse_running_count(d.pop("RunningCount", UNSET))

        def _parse_may_release(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        may_release = _parse_may_release(d.pop("MayRelease", UNSET))

        freeze = cls(
            id=id,
            scope=scope,
            reason=reason,
            cancel=cancel,
            placed_by=placed_by,
            created_utc=created_utc,
            state=state,
            tenant_id=tenant_id,
            scope_id=scope_id,
            placed_by_user_id=placed_by_user_id,
            placed_by_employee_id=placed_by_employee_id,
            guard=guard,
            budget_id=budget_id,
            placed_from=placed_from,
            released_utc=released_utc,
            released_by_user_id=released_by_user_id,
            released_from=released_from,
            release_reason=release_reason,
            subject_title=subject_title,
            held_count=held_count,
            running_count=running_count,
            may_release=may_release,
        )

        freeze.additional_properties = d
        return freeze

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

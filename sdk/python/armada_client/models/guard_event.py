from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_action_enum import GuardActionEnum
from ..models.guard_enum import GuardEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.guard_act import GuardAct


T = TypeVar("T", bound="GuardEvent")

_WIRE_NAMES = camel_names(
    "Id",
    "Guard",
    "Action",
    "Limit",
    "Used",
    "Detail",
    "Chain",
    "CreatedUtc",
    "TenantId",
    "LineageId",
    "RootLineageId",
    "EmployeeId",
    "FreezeId",
    "BudgetId",
    "Subject",
    "OtherEmployeeId",
    "EscalationId",
)


@_attrs_define
class GuardEvent:
    """
    Attributes:
        id (str):
        guard (GuardEnum):
        action (GuardActionEnum):
        limit (int):
        used (int):
        detail (str):
        chain (list[GuardAct]):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        lineage_id (None | str | Unset):
        root_lineage_id (None | str | Unset):
        employee_id (None | str | Unset):
        freeze_id (None | str | Unset):
        budget_id (None | str | Unset):
        subject (None | str | Unset):
        other_employee_id (None | str | Unset):
        escalation_id (None | str | Unset):
    """

    id: str
    guard: GuardEnum
    action: GuardActionEnum
    limit: int
    used: int
    detail: str
    chain: list[GuardAct]
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    root_lineage_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    freeze_id: None | str | Unset = UNSET
    budget_id: None | str | Unset = UNSET
    subject: None | str | Unset = UNSET
    other_employee_id: None | str | Unset = UNSET
    escalation_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        guard = self.guard.value

        action = self.action.value

        limit = self.limit

        used = self.used

        detail = self.detail

        chain = []
        for chain_item_data in self.chain:
            chain_item = chain_item_data.to_dict()
            chain.append(chain_item)

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        root_lineage_id: None | str | Unset
        if isinstance(self.root_lineage_id, Unset):
            root_lineage_id = UNSET
        else:
            root_lineage_id = self.root_lineage_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        freeze_id: None | str | Unset
        if isinstance(self.freeze_id, Unset):
            freeze_id = UNSET
        else:
            freeze_id = self.freeze_id

        budget_id: None | str | Unset
        if isinstance(self.budget_id, Unset):
            budget_id = UNSET
        else:
            budget_id = self.budget_id

        subject: None | str | Unset
        if isinstance(self.subject, Unset):
            subject = UNSET
        else:
            subject = self.subject

        other_employee_id: None | str | Unset
        if isinstance(self.other_employee_id, Unset):
            other_employee_id = UNSET
        else:
            other_employee_id = self.other_employee_id

        escalation_id: None | str | Unset
        if isinstance(self.escalation_id, Unset):
            escalation_id = UNSET
        else:
            escalation_id = self.escalation_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Guard": guard,
                "Action": action,
                "Limit": limit,
                "Used": used,
                "Detail": detail,
                "Chain": chain,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if root_lineage_id is not UNSET:
            field_dict["RootLineageId"] = root_lineage_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if freeze_id is not UNSET:
            field_dict["FreezeId"] = freeze_id
        if budget_id is not UNSET:
            field_dict["BudgetId"] = budget_id
        if subject is not UNSET:
            field_dict["Subject"] = subject
        if other_employee_id is not UNSET:
            field_dict["OtherEmployeeId"] = other_employee_id
        if escalation_id is not UNSET:
            field_dict["EscalationId"] = escalation_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.guard_act import GuardAct  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        guard = GuardEnum(d.pop("Guard"))

        action = GuardActionEnum(d.pop("Action"))

        limit = d.pop("Limit")

        used = d.pop("Used")

        detail = d.pop("Detail")

        chain = []
        _chain = d.pop("Chain")
        for chain_item_data in _chain:
            chain_item = GuardAct.from_dict(chain_item_data)

            chain.append(chain_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_root_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_lineage_id = _parse_root_lineage_id(d.pop("RootLineageId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_freeze_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        freeze_id = _parse_freeze_id(d.pop("FreezeId", UNSET))

        def _parse_budget_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        budget_id = _parse_budget_id(d.pop("BudgetId", UNSET))

        def _parse_subject(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject = _parse_subject(d.pop("Subject", UNSET))

        def _parse_other_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        other_employee_id = _parse_other_employee_id(d.pop("OtherEmployeeId", UNSET))

        def _parse_escalation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        escalation_id = _parse_escalation_id(d.pop("EscalationId", UNSET))

        guard_event = cls(
            id=id,
            guard=guard,
            action=action,
            limit=limit,
            used=used,
            detail=detail,
            chain=chain,
            created_utc=created_utc,
            tenant_id=tenant_id,
            lineage_id=lineage_id,
            root_lineage_id=root_lineage_id,
            employee_id=employee_id,
            freeze_id=freeze_id,
            budget_id=budget_id,
            subject=subject,
            other_employee_id=other_employee_id,
            escalation_id=escalation_id,
        )

        guard_event.additional_properties = d
        return guard_event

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

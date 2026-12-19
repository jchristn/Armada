from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.escalation_step_enum import EscalationStepEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EscalationStep")

_WIRE_NAMES = camel_names(
    "Id",
    "EscalationId",
    "Sequence",
    "Step",
    "CreatedUtc",
    "TenantId",
    "ByEmployeeId",
    "ByUserId",
    "ToEmployeeId",
    "Text",
)


@_attrs_define
class EscalationStep:
    """
    Attributes:
        id (str):
        escalation_id (str):
        sequence (int):
        step (EscalationStepEnum):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        by_employee_id (None | str | Unset):
        by_user_id (None | str | Unset):
        to_employee_id (None | str | Unset):
        text (None | str | Unset):
    """

    id: str
    escalation_id: str
    sequence: int
    step: EscalationStepEnum
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    by_employee_id: None | str | Unset = UNSET
    by_user_id: None | str | Unset = UNSET
    to_employee_id: None | str | Unset = UNSET
    text: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        escalation_id = self.escalation_id

        sequence = self.sequence

        step = self.step.value

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        by_employee_id: None | str | Unset
        if isinstance(self.by_employee_id, Unset):
            by_employee_id = UNSET
        else:
            by_employee_id = self.by_employee_id

        by_user_id: None | str | Unset
        if isinstance(self.by_user_id, Unset):
            by_user_id = UNSET
        else:
            by_user_id = self.by_user_id

        to_employee_id: None | str | Unset
        if isinstance(self.to_employee_id, Unset):
            to_employee_id = UNSET
        else:
            to_employee_id = self.to_employee_id

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "EscalationId": escalation_id,
                "Sequence": sequence,
                "Step": step,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if by_employee_id is not UNSET:
            field_dict["ByEmployeeId"] = by_employee_id
        if by_user_id is not UNSET:
            field_dict["ByUserId"] = by_user_id
        if to_employee_id is not UNSET:
            field_dict["ToEmployeeId"] = to_employee_id
        if text is not UNSET:
            field_dict["Text"] = text

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        escalation_id = d.pop("EscalationId")

        sequence = d.pop("Sequence")

        step = EscalationStepEnum(d.pop("Step"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        by_employee_id = _parse_by_employee_id(d.pop("ByEmployeeId", UNSET))

        def _parse_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        by_user_id = _parse_by_user_id(d.pop("ByUserId", UNSET))

        def _parse_to_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_employee_id = _parse_to_employee_id(d.pop("ToEmployeeId", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        escalation_step = cls(
            id=id,
            escalation_id=escalation_id,
            sequence=sequence,
            step=step,
            created_utc=created_utc,
            tenant_id=tenant_id,
            by_employee_id=by_employee_id,
            by_user_id=by_user_id,
            to_employee_id=to_employee_id,
            text=text,
        )

        escalation_step.additional_properties = d
        return escalation_step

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

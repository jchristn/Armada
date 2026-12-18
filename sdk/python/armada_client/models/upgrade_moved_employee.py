from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.employee_status_enum import EmployeeStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UpgradeMovedEmployee")

_WIRE_NAMES = camel_names(
    "PersonaId",
    "PersonaName",
    "EmployeeId",
    "EmployeeName",
    "Duty",
    "Status",
    "TenantId",
)


@_attrs_define
class UpgradeMovedEmployee:
    """
    Attributes:
        persona_id (str):
        persona_name (str):
        employee_id (str):
        employee_name (str):
        duty (DutyEnum):
        status (EmployeeStatusEnum):
        tenant_id (None | str | Unset):
    """

    persona_id: str
    persona_name: str
    employee_id: str
    employee_name: str
    duty: DutyEnum
    status: EmployeeStatusEnum
    tenant_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        persona_id = self.persona_id

        persona_name = self.persona_name

        employee_id = self.employee_id

        employee_name = self.employee_name

        duty = self.duty.value

        status = self.status.value

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PersonaId": persona_id,
                "PersonaName": persona_name,
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Duty": duty,
                "Status": status,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        persona_id = d.pop("PersonaId")

        persona_name = d.pop("PersonaName")

        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        duty = DutyEnum(d.pop("Duty"))

        status = EmployeeStatusEnum(d.pop("Status"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        upgrade_moved_employee = cls(
            persona_id=persona_id,
            persona_name=persona_name,
            employee_id=employee_id,
            employee_name=employee_name,
            duty=duty,
            status=status,
            tenant_id=tenant_id,
        )

        upgrade_moved_employee.additional_properties = d
        return upgrade_moved_employee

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

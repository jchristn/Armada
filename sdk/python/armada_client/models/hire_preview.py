from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_revision_origin_enum import EmployeeRevisionOriginEnum
from ..models.guard_enum import GuardEnum
from ..models.hire_outcome_enum import HireOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee import Employee
    from ..models.hire_authority_line import HireAuthorityLine
    from ..models.hire_guard_line import HireGuardLine


T = TypeVar("T", bound="HirePreview")

_WIRE_NAMES = camel_names(
    "Outcome",
    "Employee",
    "Origin",
    "Authority",
    "Guards",
    "Message",
    "Code",
    "Guard",
    "TemplateId",
    "HirerEmployeeId",
)


@_attrs_define
class HirePreview:
    """
    Attributes:
        outcome (HireOutcomeEnum):
        employee (Employee):
        origin (EmployeeRevisionOriginEnum):
        authority (list[HireAuthorityLine]):
        guards (list[HireGuardLine]):
        message (None | str | Unset):
        code (None | str | Unset):
        guard (GuardEnum | None | Unset):
        template_id (None | str | Unset):
        hirer_employee_id (None | str | Unset):
    """

    outcome: HireOutcomeEnum
    employee: Employee
    origin: EmployeeRevisionOriginEnum
    authority: list[HireAuthorityLine]
    guards: list[HireGuardLine]
    message: None | str | Unset = UNSET
    code: None | str | Unset = UNSET
    guard: GuardEnum | None | Unset = UNSET
    template_id: None | str | Unset = UNSET
    hirer_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        outcome = self.outcome.value

        employee = self.employee.to_dict()

        origin = self.origin.value

        authority = []
        for authority_item_data in self.authority:
            authority_item = authority_item_data.to_dict()
            authority.append(authority_item)

        guards = []
        for guards_item_data in self.guards:
            guards_item = guards_item_data.to_dict()
            guards.append(guards_item)

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        guard: None | str | Unset
        if isinstance(self.guard, Unset):
            guard = UNSET
        elif isinstance(self.guard, GuardEnum):
            guard = self.guard.value
        else:
            guard = self.guard

        template_id: None | str | Unset
        if isinstance(self.template_id, Unset):
            template_id = UNSET
        else:
            template_id = self.template_id

        hirer_employee_id: None | str | Unset
        if isinstance(self.hirer_employee_id, Unset):
            hirer_employee_id = UNSET
        else:
            hirer_employee_id = self.hirer_employee_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "Employee": employee,
                "Origin": origin,
                "Authority": authority,
                "Guards": guards,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message
        if code is not UNSET:
            field_dict["Code"] = code
        if guard is not UNSET:
            field_dict["Guard"] = guard
        if template_id is not UNSET:
            field_dict["TemplateId"] = template_id
        if hirer_employee_id is not UNSET:
            field_dict["HirerEmployeeId"] = hirer_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.hire_authority_line import HireAuthorityLine  # noqa: PLC0415
        from ..models.hire_guard_line import HireGuardLine  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = HireOutcomeEnum(d.pop("Outcome"))

        employee = Employee.from_dict(d.pop("Employee"))

        origin = EmployeeRevisionOriginEnum(d.pop("Origin"))

        authority = []
        _authority = d.pop("Authority")
        for authority_item_data in _authority:
            authority_item = HireAuthorityLine.from_dict(authority_item_data)

            authority.append(authority_item)

        guards = []
        _guards = d.pop("Guards")
        for guards_item_data in _guards:
            guards_item = HireGuardLine.from_dict(guards_item_data)

            guards.append(guards_item)

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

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

        def _parse_template_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template_id = _parse_template_id(d.pop("TemplateId", UNSET))

        def _parse_hirer_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hirer_employee_id = _parse_hirer_employee_id(d.pop("HirerEmployeeId", UNSET))

        hire_preview = cls(
            outcome=outcome,
            employee=employee,
            origin=origin,
            authority=authority,
            guards=guards,
            message=message,
            code=code,
            guard=guard,
            template_id=template_id,
            hirer_employee_id=hirer_employee_id,
        )

        hire_preview.additional_properties = d
        return hire_preview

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

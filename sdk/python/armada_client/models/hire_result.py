from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_enum import GuardEnum
from ..models.hire_outcome_enum import HireOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_item import AuthorityItem
    from ..models.employee import Employee
    from ..models.employee_revision import EmployeeRevision


T = TypeVar("T", bound="HireResult")

_WIRE_NAMES = camel_names(
    "Outcome",
    "Authority",
    "Message",
    "Employee",
    "Revision",
    "HireRequestId",
    "Guard",
)


@_attrs_define
class HireResult:
    """
    Attributes:
        outcome (HireOutcomeEnum):
        authority (list[AuthorityItem]):
        message (str):
        employee (Employee | None | Unset):
        revision (EmployeeRevision | None | Unset):
        hire_request_id (None | str | Unset):
        guard (GuardEnum | None | Unset):
    """

    outcome: HireOutcomeEnum
    authority: list[AuthorityItem]
    message: str
    employee: Employee | None | Unset = UNSET
    revision: EmployeeRevision | None | Unset = UNSET
    hire_request_id: None | str | Unset = UNSET
    guard: GuardEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.employee_revision import EmployeeRevision  # noqa: PLC0415

        outcome = self.outcome.value

        authority = []
        for authority_item_data in self.authority:
            authority_item = authority_item_data.to_dict()
            authority.append(authority_item)

        message = self.message

        employee: dict[str, Any] | None | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        elif isinstance(self.employee, Employee):
            employee = self.employee.to_dict()
        else:
            employee = self.employee

        revision: dict[str, Any] | None | Unset
        if isinstance(self.revision, Unset):
            revision = UNSET
        elif isinstance(self.revision, EmployeeRevision):
            revision = self.revision.to_dict()
        else:
            revision = self.revision

        hire_request_id: None | str | Unset
        if isinstance(self.hire_request_id, Unset):
            hire_request_id = UNSET
        else:
            hire_request_id = self.hire_request_id

        guard: None | str | Unset
        if isinstance(self.guard, Unset):
            guard = UNSET
        elif isinstance(self.guard, GuardEnum):
            guard = self.guard.value
        else:
            guard = self.guard

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "Authority": authority,
                "Message": message,
            }
        )
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if revision is not UNSET:
            field_dict["Revision"] = revision
        if hire_request_id is not UNSET:
            field_dict["HireRequestId"] = hire_request_id
        if guard is not UNSET:
            field_dict["Guard"] = guard

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_item import AuthorityItem  # noqa: PLC0415
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.employee_revision import EmployeeRevision  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = HireOutcomeEnum(d.pop("Outcome"))

        authority = []
        _authority = d.pop("Authority")
        for authority_item_data in _authority:
            authority_item = AuthorityItem.from_dict(authority_item_data)

            authority.append(authority_item)

        message = d.pop("Message")

        def _parse_employee(data: object) -> Employee | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                employee_type_0 = Employee.from_dict(data)

                return employee_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Employee | None | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_revision(data: object) -> EmployeeRevision | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                revision_type_0 = EmployeeRevision.from_dict(data)

                return revision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeeRevision | None | Unset, data)

        revision = _parse_revision(d.pop("Revision", UNSET))

        def _parse_hire_request_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hire_request_id = _parse_hire_request_id(d.pop("HireRequestId", UNSET))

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

        hire_result = cls(
            outcome=outcome,
            authority=authority,
            message=message,
            employee=employee,
            revision=revision,
            hire_request_id=hire_request_id,
            guard=guard,
        )

        hire_result.additional_properties = d
        return hire_result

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

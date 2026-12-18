from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_decision import AuthorityDecision
    from ..models.authority_preview_line import AuthorityPreviewLine
    from ..models.containment_statement import ContainmentStatement


T = TypeVar("T", bound="AuthorityPreview")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Lines",
    "NotCovered",
    "Decision",
    "Containment",
)


@_attrs_define
class AuthorityPreview:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        lines (list[AuthorityPreviewLine]):
        not_covered (list[str]):
        decision (AuthorityDecision | None | Unset):
        containment (ContainmentStatement | None | Unset):
    """

    employee_id: str
    employee_name: str
    lines: list[AuthorityPreviewLine]
    not_covered: list[str]
    decision: AuthorityDecision | None | Unset = UNSET
    containment: ContainmentStatement | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415

        employee_id = self.employee_id

        employee_name = self.employee_name

        lines = []
        for lines_item_data in self.lines:
            lines_item = lines_item_data.to_dict()
            lines.append(lines_item)

        not_covered = self.not_covered

        decision: dict[str, Any] | None | Unset
        if isinstance(self.decision, Unset):
            decision = UNSET
        elif isinstance(self.decision, AuthorityDecision):
            decision = self.decision.to_dict()
        else:
            decision = self.decision

        containment: dict[str, Any] | None | Unset
        if isinstance(self.containment, Unset):
            containment = UNSET
        elif isinstance(self.containment, ContainmentStatement):
            containment = self.containment.to_dict()
        else:
            containment = self.containment

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Lines": lines,
                "NotCovered": not_covered,
            }
        )
        if decision is not UNSET:
            field_dict["Decision"] = decision
        if containment is not UNSET:
            field_dict["Containment"] = containment

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415
        from ..models.authority_preview_line import AuthorityPreviewLine  # noqa: PLC0415
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        lines = []
        _lines = d.pop("Lines")
        for lines_item_data in _lines:
            lines_item = AuthorityPreviewLine.from_dict(lines_item_data)

            lines.append(lines_item)

        not_covered = cast(list[str], d.pop("NotCovered"))

        def _parse_decision(data: object) -> AuthorityDecision | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                decision_type_0 = AuthorityDecision.from_dict(data)

                return decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityDecision | None | Unset, data)

        decision = _parse_decision(d.pop("Decision", UNSET))

        def _parse_containment(data: object) -> ContainmentStatement | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                containment_type_0 = ContainmentStatement.from_dict(data)

                return containment_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContainmentStatement | None | Unset, data)

        containment = _parse_containment(d.pop("Containment", UNSET))

        authority_preview = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            lines=lines,
            not_covered=not_covered,
            decision=decision,
            containment=containment,
        )

        authority_preview.additional_properties = d
        return authority_preview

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

from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.manifest_step_kind_enum import ManifestStepKindEnum
from ..models.manifest_step_outcome_enum import ManifestStepOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.manifest_field_change import ManifestFieldChange
    from ..models.manifest_inverse import ManifestInverse


T = TypeVar("T", bound="ManifestStep")

_WIRE_NAMES = camel_names(
    "Order",
    "Kind",
    "EmployeeName",
    "Line",
    "Changes",
    "Outcome",
    "EmployeeId",
    "Message",
    "Inverse",
)


@_attrs_define
class ManifestStep:
    """
    Attributes:
        order (int):
        kind (ManifestStepKindEnum):
        employee_name (str):
        line (int):
        changes (list[ManifestFieldChange]):
        outcome (ManifestStepOutcomeEnum):
        employee_id (None | str | Unset):
        message (None | str | Unset):
        inverse (ManifestInverse | None | Unset):
    """

    order: int
    kind: ManifestStepKindEnum
    employee_name: str
    line: int
    changes: list[ManifestFieldChange]
    outcome: ManifestStepOutcomeEnum
    employee_id: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    inverse: ManifestInverse | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.manifest_inverse import ManifestInverse  # noqa: PLC0415

        order = self.order

        kind = self.kind.value

        employee_name = self.employee_name

        line = self.line

        changes = []
        for changes_item_data in self.changes:
            changes_item = changes_item_data.to_dict()
            changes.append(changes_item)

        outcome = self.outcome.value

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        inverse: dict[str, Any] | None | Unset
        if isinstance(self.inverse, Unset):
            inverse = UNSET
        elif isinstance(self.inverse, ManifestInverse):
            inverse = self.inverse.to_dict()
        else:
            inverse = self.inverse

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Order": order,
                "Kind": kind,
                "EmployeeName": employee_name,
                "Line": line,
                "Changes": changes,
                "Outcome": outcome,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if message is not UNSET:
            field_dict["Message"] = message
        if inverse is not UNSET:
            field_dict["Inverse"] = inverse

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.manifest_field_change import ManifestFieldChange  # noqa: PLC0415
        from ..models.manifest_inverse import ManifestInverse  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        order = d.pop("Order")

        kind = ManifestStepKindEnum(d.pop("Kind"))

        employee_name = d.pop("EmployeeName")

        line = d.pop("Line")

        changes = []
        _changes = d.pop("Changes")
        for changes_item_data in _changes:
            changes_item = ManifestFieldChange.from_dict(changes_item_data)

            changes.append(changes_item)

        outcome = ManifestStepOutcomeEnum(d.pop("Outcome"))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_inverse(data: object) -> ManifestInverse | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                inverse_type_0 = ManifestInverse.from_dict(data)

                return inverse_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ManifestInverse | None | Unset, data)

        inverse = _parse_inverse(d.pop("Inverse", UNSET))

        manifest_step = cls(
            order=order,
            kind=kind,
            employee_name=employee_name,
            line=line,
            changes=changes,
            outcome=outcome,
            employee_id=employee_id,
            message=message,
            inverse=inverse,
        )

        manifest_step.additional_properties = d
        return manifest_step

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

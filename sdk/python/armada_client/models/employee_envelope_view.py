from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_envelope import EmployeeEnvelope
    from ..models.envelope_measurement import EnvelopeMeasurement


T = TypeVar("T", bound="EmployeeEnvelopeView")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Configured",
    "Measured",
)


@_attrs_define
class EmployeeEnvelopeView:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        configured (list[EmployeeEnvelope]):
        measured (list[EnvelopeMeasurement]):
    """

    employee_id: str
    employee_name: str
    configured: list[EmployeeEnvelope]
    measured: list[EnvelopeMeasurement]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        configured = []
        for configured_item_data in self.configured:
            configured_item = configured_item_data.to_dict()
            configured.append(configured_item)

        measured = []
        for measured_item_data in self.measured:
            measured_item = measured_item_data.to_dict()
            measured.append(measured_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Configured": configured,
                "Measured": measured,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_envelope import EmployeeEnvelope  # noqa: PLC0415
        from ..models.envelope_measurement import EnvelopeMeasurement  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        configured = []
        _configured = d.pop("Configured")
        for configured_item_data in _configured:
            configured_item = EmployeeEnvelope.from_dict(configured_item_data)

            configured.append(configured_item)

        measured = []
        _measured = d.pop("Measured")
        for measured_item_data in _measured:
            measured_item = EnvelopeMeasurement.from_dict(measured_item_data)

            measured.append(measured_item)

        employee_envelope_view = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            configured=configured,
            measured=measured,
        )

        employee_envelope_view.additional_properties = d
        return employee_envelope_view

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

from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.upgrade_count import UpgradeCount
    from ..models.upgrade_finding import UpgradeFinding
    from ..models.upgrade_moved_employee import UpgradeMovedEmployee


T = TypeVar("T", bound="UpgradeReportDetail")

_WIRE_NAMES = camel_names(
    "Employees",
    "Counts",
    "Findings",
    "Mismatches",
    "Dropped",
    "ClearTextFiles",
)


@_attrs_define
class UpgradeReportDetail:
    """
    Attributes:
        employees (list[UpgradeMovedEmployee]):
        counts (list[UpgradeCount]):
        findings (list[UpgradeFinding]):
        mismatches (list[str]):
        dropped (list[str]):
        clear_text_files (list[str]):
    """

    employees: list[UpgradeMovedEmployee]
    counts: list[UpgradeCount]
    findings: list[UpgradeFinding]
    mismatches: list[str]
    dropped: list[str]
    clear_text_files: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employees = []
        for employees_item_data in self.employees:
            employees_item = employees_item_data.to_dict()
            employees.append(employees_item)

        counts = []
        for counts_item_data in self.counts:
            counts_item = counts_item_data.to_dict()
            counts.append(counts_item)

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        mismatches = self.mismatches

        dropped = self.dropped

        clear_text_files = self.clear_text_files

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Employees": employees,
                "Counts": counts,
                "Findings": findings,
                "Mismatches": mismatches,
                "Dropped": dropped,
                "ClearTextFiles": clear_text_files,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.upgrade_count import UpgradeCount  # noqa: PLC0415
        from ..models.upgrade_finding import UpgradeFinding  # noqa: PLC0415
        from ..models.upgrade_moved_employee import UpgradeMovedEmployee  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employees = []
        _employees = d.pop("Employees")
        for employees_item_data in _employees:
            employees_item = UpgradeMovedEmployee.from_dict(employees_item_data)

            employees.append(employees_item)

        counts = []
        _counts = d.pop("Counts")
        for counts_item_data in _counts:
            counts_item = UpgradeCount.from_dict(counts_item_data)

            counts.append(counts_item)

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = UpgradeFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        mismatches = cast(list[str], d.pop("Mismatches"))

        dropped = cast(list[str], d.pop("Dropped"))

        clear_text_files = cast(list[str], d.pop("ClearTextFiles"))

        upgrade_report_detail = cls(
            employees=employees,
            counts=counts,
            findings=findings,
            mismatches=mismatches,
            dropped=dropped,
            clear_text_files=clear_text_files,
        )

        upgrade_report_detail.additional_properties = d
        return upgrade_report_detail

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

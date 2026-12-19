from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.slice_fit_result_enum import SliceFitResultEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.plan_slice_finding import PlanSliceFinding
    from ..models.slice_fit import SliceFit


T = TypeVar("T", bound="PlanFitReport")

_WIRE_NAMES = camel_names(
    "Fits",
    "Result",
    "Slices",
    "Findings",
    "ContractErrors",
    "Summary",
    "PlanId",
    "ContractVersion",
)


@_attrs_define
class PlanFitReport:
    """
    Attributes:
        fits (bool):
        result (SliceFitResultEnum):
        slices (list[SliceFit]):
        findings (list[PlanSliceFinding]):
        contract_errors (list[str]):
        summary (str):
        plan_id (None | str | Unset):
        contract_version (int | None | Unset):
    """

    fits: bool
    result: SliceFitResultEnum
    slices: list[SliceFit]
    findings: list[PlanSliceFinding]
    contract_errors: list[str]
    summary: str
    plan_id: None | str | Unset = UNSET
    contract_version: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        fits = self.fits

        result = self.result.value

        slices = []
        for slices_item_data in self.slices:
            slices_item = slices_item_data.to_dict()
            slices.append(slices_item)

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        contract_errors = self.contract_errors

        summary = self.summary

        plan_id: None | str | Unset
        if isinstance(self.plan_id, Unset):
            plan_id = UNSET
        else:
            plan_id = self.plan_id

        contract_version: int | None | Unset
        if isinstance(self.contract_version, Unset):
            contract_version = UNSET
        else:
            contract_version = self.contract_version

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Fits": fits,
                "Result": result,
                "Slices": slices,
                "Findings": findings,
                "ContractErrors": contract_errors,
                "Summary": summary,
            }
        )
        if plan_id is not UNSET:
            field_dict["PlanId"] = plan_id
        if contract_version is not UNSET:
            field_dict["ContractVersion"] = contract_version

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.plan_slice_finding import PlanSliceFinding  # noqa: PLC0415
        from ..models.slice_fit import SliceFit  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        fits = d.pop("Fits")

        result = SliceFitResultEnum(d.pop("Result"))

        slices = []
        _slices = d.pop("Slices")
        for slices_item_data in _slices:
            slices_item = SliceFit.from_dict(slices_item_data)

            slices.append(slices_item)

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = PlanSliceFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        contract_errors = cast(list[str], d.pop("ContractErrors"))

        summary = d.pop("Summary")

        def _parse_plan_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        plan_id = _parse_plan_id(d.pop("PlanId", UNSET))

        def _parse_contract_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        contract_version = _parse_contract_version(d.pop("ContractVersion", UNSET))

        plan_fit_report = cls(
            fits=fits,
            result=result,
            slices=slices,
            findings=findings,
            contract_errors=contract_errors,
            summary=summary,
            plan_id=plan_id,
            contract_version=contract_version,
        )

        plan_fit_report.additional_properties = d
        return plan_fit_report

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

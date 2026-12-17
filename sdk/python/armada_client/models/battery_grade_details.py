from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.battery_command_outcome import BatteryCommandOutcome
    from ..models.battery_file_comparison import BatteryFileComparison
    from ..models.battery_mutant_outcome import BatteryMutantOutcome
    from ..models.battery_seeded_match import BatterySeededMatch


T = TypeVar("T", bound="BatteryGradeDetails")

_WIRE_NAMES = camel_names(
    "Commands",
    "Files",
    "Mutants",
    "Matched",
    "Missed",
    "FalsePositives",
    "FalsePositiveCount",
    "FindingCount",
    "Verdict",
    "SchemaError",
    "Rubric",
)


@_attrs_define
class BatteryGradeDetails:
    """
    Attributes:
        commands (list[BatteryCommandOutcome]):
        files (list[BatteryFileComparison]):
        mutants (list[BatteryMutantOutcome]):
        matched (list[BatterySeededMatch]):
        missed (list[str]):
        false_positives (list[str]):
        false_positive_count (int):
        finding_count (int):
        verdict (None | str | Unset):
        schema_error (None | str | Unset):
        rubric (None | str | Unset):
    """

    commands: list[BatteryCommandOutcome]
    files: list[BatteryFileComparison]
    mutants: list[BatteryMutantOutcome]
    matched: list[BatterySeededMatch]
    missed: list[str]
    false_positives: list[str]
    false_positive_count: int
    finding_count: int
    verdict: None | str | Unset = UNSET
    schema_error: None | str | Unset = UNSET
    rubric: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        commands = []
        for commands_item_data in self.commands:
            commands_item = commands_item_data.to_dict()
            commands.append(commands_item)

        files = []
        for files_item_data in self.files:
            files_item = files_item_data.to_dict()
            files.append(files_item)

        mutants = []
        for mutants_item_data in self.mutants:
            mutants_item = mutants_item_data.to_dict()
            mutants.append(mutants_item)

        matched = []
        for matched_item_data in self.matched:
            matched_item = matched_item_data.to_dict()
            matched.append(matched_item)

        missed = self.missed

        false_positives = self.false_positives

        false_positive_count = self.false_positive_count

        finding_count = self.finding_count

        verdict: None | str | Unset
        if isinstance(self.verdict, Unset):
            verdict = UNSET
        else:
            verdict = self.verdict

        schema_error: None | str | Unset
        if isinstance(self.schema_error, Unset):
            schema_error = UNSET
        else:
            schema_error = self.schema_error

        rubric: None | str | Unset
        if isinstance(self.rubric, Unset):
            rubric = UNSET
        else:
            rubric = self.rubric

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Commands": commands,
                "Files": files,
                "Mutants": mutants,
                "Matched": matched,
                "Missed": missed,
                "FalsePositives": false_positives,
                "FalsePositiveCount": false_positive_count,
                "FindingCount": finding_count,
            }
        )
        if verdict is not UNSET:
            field_dict["Verdict"] = verdict
        if schema_error is not UNSET:
            field_dict["SchemaError"] = schema_error
        if rubric is not UNSET:
            field_dict["Rubric"] = rubric

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.battery_command_outcome import BatteryCommandOutcome  # noqa: PLC0415
        from ..models.battery_file_comparison import BatteryFileComparison  # noqa: PLC0415
        from ..models.battery_mutant_outcome import BatteryMutantOutcome  # noqa: PLC0415
        from ..models.battery_seeded_match import BatterySeededMatch  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        commands = []
        _commands = d.pop("Commands")
        for commands_item_data in _commands:
            commands_item = BatteryCommandOutcome.from_dict(commands_item_data)

            commands.append(commands_item)

        files = []
        _files = d.pop("Files")
        for files_item_data in _files:
            files_item = BatteryFileComparison.from_dict(files_item_data)

            files.append(files_item)

        mutants = []
        _mutants = d.pop("Mutants")
        for mutants_item_data in _mutants:
            mutants_item = BatteryMutantOutcome.from_dict(mutants_item_data)

            mutants.append(mutants_item)

        matched = []
        _matched = d.pop("Matched")
        for matched_item_data in _matched:
            matched_item = BatterySeededMatch.from_dict(matched_item_data)

            matched.append(matched_item)

        missed = cast(list[str], d.pop("Missed"))

        false_positives = cast(list[str], d.pop("FalsePositives"))

        false_positive_count = d.pop("FalsePositiveCount")

        finding_count = d.pop("FindingCount")

        def _parse_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verdict = _parse_verdict(d.pop("Verdict", UNSET))

        def _parse_schema_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        schema_error = _parse_schema_error(d.pop("SchemaError", UNSET))

        def _parse_rubric(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rubric = _parse_rubric(d.pop("Rubric", UNSET))

        battery_grade_details = cls(
            commands=commands,
            files=files,
            mutants=mutants,
            matched=matched,
            missed=missed,
            false_positives=false_positives,
            false_positive_count=false_positive_count,
            finding_count=finding_count,
            verdict=verdict,
            schema_error=schema_error,
            rubric=rubric,
        )

        battery_grade_details.additional_properties = d
        return battery_grade_details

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
